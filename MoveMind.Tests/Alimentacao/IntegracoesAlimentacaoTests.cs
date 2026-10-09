using Microsoft.Extensions.Options;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Helpers;
using System.Net;
using System.Text;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class IntegracoesAlimentacaoTests
{
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> execute) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => execute(request, cancellationToken);
    }

    private static HttpResponseMessage Json(string value, HttpStatusCode code = HttpStatusCode.OK) => new(code) { Content = new StringContent(value, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task GeminiEnviaImagemTransitoriaSchemaEChaveEmHeaderSemRetencao()
    {
        var handler = new Handler(async (request, ct) =>
        {
            Assert.Equal("https://generativelanguage.googleapis.com/v1beta/interactions", request.RequestUri!.AbsoluteUri);
            Assert.Equal("dummy-gemini-key", Assert.Single(request.Headers.GetValues("x-goog-api-key")));
            var body = await request.Content!.ReadAsStringAsync(ct);
            Assert.Contains("\"store\":false", body); Assert.Contains("\"schema\"", body); Assert.Contains("image/png", body);
            return Json("""
                {"status":"completed","steps":[{"type":"model_output","content":[{"type":"text","text":"{\"alimentos\":[{\"nome\":\"Arroz\",\"preparo\":\"cozido\",\"gramasEstimados\":120,\"confianca\":0.8},{\"nome\":\"Feijao\",\"preparo\":null,\"gramasEstimados\":null,\"confianca\":null}],\"avisos\":[\"Peso estimado\"]}"}]}]}
                """);
        });
        using var http = new HttpClient(handler);
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy-gemini-key" }));
        var result = await service.IdentificarAsync(AlimentacaoTests.Png, "image/png");
        Assert.Equal(2, result.Alimentos.Length); Assert.Equal(120, result.Alimentos[0].GramasEstimados); Assert.Null(result.Alimentos[1].Confianca);
    }

    [Theory]
    [InlineData("{\"alimentos\":[{\"nome\":\"Arroz\",\"confianca\":2}],\"avisos\":[]}")]
    [InlineData("{\"alimentos\":[{\"nome\":\"Arroz\",\"gramasEstimados\":-1}],\"avisos\":[]}")]
    [InlineData("{\"alimentos\":[{\"nome\":\"Arroz\",\"gramasEstimados\":0.0001}],\"avisos\":[]}")]
    [InlineData("{\"alimentos\":[{\"nome\":\"\"}],\"avisos\":[]}")]
    [InlineData("{\"alimentos\":null,\"avisos\":[]}")]
    [InlineData("{}")]
    public void GeminiRejeitaEstruturaEValoresInvalidos(string json)
        => Assert.Throws<IntegracaoAlimentacaoException>(() => GeminiIdentificacaoImagemRefeicaoService.ValidarResultado(json, "fake"));

    [Fact]
    public void GeminiAceitaNenhumAlimentoSemInventarResultado()
    {
        var result = GeminiIdentificacaoImagemRefeicaoService.ValidarResultado("{\"alimentos\":[],\"avisos\":[\"Nenhum alimento visivel\"]}", "fake");
        Assert.Empty(result.Alimentos); Assert.Single(result.Avisos);
    }

    [Theory]
    [InlineData(429, "GEMINI_LIMITE")]
    [InlineData(403, "GEMINI_CREDENCIAIS")]
    [InlineData(503, "GEMINI_INDISPONIVEL")]
    public async Task GeminiFalhasSaoSegurasESemRetry(int status, string codigo)
    {
        var calls = 0;
        using var http = new HttpClient(new Handler((r, ct) => { calls++; return Task.FromResult(Json("provider private details", (HttpStatusCode)status)); }));
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal(codigo, ex.Codigo); Assert.Equal(codigo, ex.Message); Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GeminiTimeoutNaoFazNovaChamada()
    {
        var calls = 0;
        using var http = new HttpClient(new Handler(async (r, ct) => { calls++; await Task.Delay(TimeSpan.FromSeconds(10), ct); return Json("{}"); }));
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy", TimeoutSegundos = 1 }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_TIMEOUT", ex.Codigo); Assert.Equal(1, calls);
    }

    [Fact]
    public async Task GeminiRespostaJsonInvalidaViraFalhaDoProvedor()
    {
        using var http = new HttpClient(new Handler((r, ct) => Task.FromResult(Json("invalid-json"))));
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_JSON_INVALIDO", ex.Codigo);
    }

    [Fact]
    public async Task SupabaseSecretAtualUsaApikeyEUrlTemporariaExclusao404Idempotente()
    {
        using var http = new HttpClient(new Handler(async (request, ct) =>
        {
            Assert.Equal("sb_secret_dummy", Assert.Single(request.Headers.GetValues("apikey")));
            Assert.Null(request.Headers.Authorization);
            if (request.RequestUri!.AbsolutePath.StartsWith("/storage/v1/bucket/", StringComparison.Ordinal)) return Json("{\"public\":false}");
            if (request.RequestUri!.AbsolutePath.Contains("/sign/"))
            {
                Assert.Contains("300", await request.Content!.ReadAsStringAsync(ct));
                return Json("{\"signedURL\":\"/object/sign/bucket/1/photo.png?token=dummy\"}");
            }
            return Json("{}", HttpStatusCode.NotFound);
        }));
        var service = new SupabaseImagemRefeicaoStorage(http,
            Options.Create(new SupabaseOptions { Url = "https://storage.test", SecretKey = "sb_secret_dummy", Bucket = "bucket" }), Options.Create(new AnaliseRefeicaoOptions()));
        var photo = await service.AssinarAsync("1/photo.png");
        Assert.StartsWith("https://storage.test/storage/v1/object/sign/", photo.Url);
        Assert.InRange(photo.ExpiraEmUtc, DateTime.UtcNow.AddMinutes(4.9), DateTime.UtcNow.AddMinutes(5.1));
        await service.ExcluirAsync("1/photo.png");
    }

    [Fact]
    public async Task SupabaseRecusaBucketPublicoAntesDeEnviarFoto()
    {
        var chamadas = 0;
        using var http = new HttpClient(new Handler((request, ct) =>
        {
            chamadas++; Assert.Contains("/bucket/", request.RequestUri!.AbsolutePath);
            return Task.FromResult(Json("{\"public\":true}"));
        }));
        var service = new SupabaseImagemRefeicaoStorage(http,
            Options.Create(new SupabaseOptions { Url = "https://storage.test", SecretKey = "sb_secret_dummy", Bucket = "bucket" }), Options.Create(new AnaliseRefeicaoOptions()));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.EnviarAsync("1/photo.png", AlimentacaoTests.Png, "image/png"));
        Assert.Equal("STORAGE_BUCKET_PUBLICO", ex.Codigo); Assert.Equal(1, chamadas);
    }

    [Fact]
    public void ValidacaoRecusaArquivoRenomeadoCorrompidoEOuTruncado()
    {
        Assert.Equal("image/png", ValidacaoImagemRefeicao.ContentType(AlimentacaoTests.Png));
        Assert.Null(ValidacaoImagemRefeicao.ContentType(Encoding.UTF8.GetBytes("arquivo qualquer.png")));
        Assert.Null(ValidacaoImagemRefeicao.ContentType(AlimentacaoTests.Png[..20]));
        var corrupto = AlimentacaoTests.Png.ToArray(); corrupto[40] ^= 1;
        Assert.Null(ValidacaoImagemRefeicao.ContentType(corrupto));
    }
}
