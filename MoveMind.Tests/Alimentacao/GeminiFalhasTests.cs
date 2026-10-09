using Microsoft.Extensions.Options;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class GeminiFalhasTests
{
    private sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> execute) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) => execute(request, cancellationToken);
    }

    private static HttpResponseMessage Json(string body, int code = 200) => new((HttpStatusCode)code)
    { Content = new StringContent(body, Encoding.UTF8, "application/json") };
    private static GeminiOptions Config(string model = "gemini-3.5-flash-lite") => new() { ApiKey = "dummy-private-key", Model = model };
    private const string Completa = """
        {"status":"completed","steps":[{"type":"thought"},{"type":"model_output","content":[{"type":"text","text":"{\"alimentos\":[],\"avisos\":[\"Nenhum alimento visivel\"]}"}]}]}
        """;

    [Theory]
    [InlineData(180)]
    [InlineData(300)]
    public async Task TimeoutLongoConfiguradoEValidoSemTravaLegadaDe90Segundos(int segundos)
    {
        var config = Config(); config.TimeoutSegundos = segundos;
        using var http = new HttpClient(new Handler((r, ct) => Task.FromResult(Json(Completa))));
        var result = await new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(config))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png");
        Assert.Equal(config.Model, result.Modelo);
    }

    [Fact]
    public async Task TimeoutAcimaDoLimiteNaoEnviaFoto()
    {
        var config = Config(); config.TimeoutSegundos = 301; var chamadas = 0;
        using var http = new HttpClient(new Handler((r, ct) => { chamadas++; return Task.FromResult(Json(Completa)); }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() =>
            new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(config)).IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_CONFIGURACAO_INVALIDA", ex.Codigo); Assert.Equal(0, chamadas);
    }

    [Theory]
    [InlineData(400, "GEMINI_REQUISICAO_INVALIDA", false)]
    [InlineData(401, "GEMINI_CREDENCIAIS", false)]
    [InlineData(402, "GEMINI_SALDO_ESGOTADO", false)]
    [InlineData(403, "GEMINI_CREDENCIAIS", false)]
    [InlineData(404, "GEMINI_MODELO_NAO_ENCONTRADO", false)]
    [InlineData(413, "GEMINI_IMAGEM_GRANDE", false)]
    [InlineData(415, "GEMINI_FORMATO_IMAGEM", false)]
    [InlineData(422, "GEMINI_REQUISICAO_INVALIDA", false)]
    [InlineData(416, "GEMINI_REQUISICAO_INVALIDA", false)]
    [InlineData(409, "GEMINI_CONFLITO", true)]
    [InlineData(499, "GEMINI_CANCELADO", true)]
    [InlineData(429, "GEMINI_LIMITE", true)]
    [InlineData(500, "GEMINI_ERRO_INTERNO", true)]
    [InlineData(501, "GEMINI_MODELO_INCOMPATIVEL", false)]
    [InlineData(502, "GEMINI_INDISPONIVEL", true)]
    [InlineData(503, "GEMINI_INDISPONIVEL", true)]
    [InlineData(504, "GEMINI_TIMEOUT", true)]
    [InlineData(418, "GEMINI_FALHOU", true)]
    public async Task StatusHttpRecebeMensagemAcaoEModeloSemExporCorpo(int httpCode, string codigo, bool recuperavel)
    {
        var chamadas = 0;
        using var http = new HttpClient(new Handler((r, ct) =>
        { chamadas++; return Task.FromResult(Json("{\"error\":{\"code\":\"private-code-dummy-private-key\",\"message\":\"PRIVATE IMAGE AND API KEY\"}}", httpCode)); }));
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal(codigo, ex.Codigo); Assert.Equal(recuperavel, ex.Recuperavel); Assert.Equal(codigo, ex.Message);
        Assert.Equal(httpCode, ex.Detalhes!.StatusHttpProvedor); Assert.Equal("gemini-3.5-flash-lite", ex.Detalhes.Modelo);
        Assert.NotEmpty(ex.Detalhes.Mensagem); Assert.NotEmpty(ex.Detalhes.AcaoRecomendada); Assert.Null(ex.Detalhes.CodigoProvedor);
        Assert.DoesNotContain("PRIVATE", JsonSerializer.Serialize(ex.Detalhes)); Assert.Equal(1, chamadas);
    }

    [Theory]
    [InlineData("gemini-3.8-flash")]
    [InlineData("gemini-3.6-flash")]
    [InlineData("gemini-3.5-flash-lite")]
    [InlineData("gemini-3.1-flash-lite")]
    [InlineData("gemini-2.5-flash-lite")]
    [InlineData("gemini-2.5-pro")]
    [InlineData("models/gemini-3.5-flash-lite")]
    public async Task ModelosCompartilhamContratoSemTrocaAutomatica(string model)
    {
        var normalized = model.Replace("models/", "");
        using var http = new HttpClient(new Handler(async (r, ct) =>
        {
            using var doc = JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct));
            Assert.Equal(normalized, doc.RootElement.GetProperty("model").GetString());
            Assert.False(doc.RootElement.GetProperty("store").GetBoolean());
            Assert.Equal("low", doc.RootElement.GetProperty("generation_config").GetProperty("thinking_level").GetString());
            Assert.Equal(4096, doc.RootElement.GetProperty("generation_config").GetProperty("max_output_tokens").GetInt32());
            Assert.Contains("schema", await r.Content.ReadAsStringAsync(ct));
            return Json(Completa);
        }));
        var result = await new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config(model))).IdentificarAsync(AlimentacaoTests.Png, "image/png");
        Assert.Equal(normalized, result.Modelo); Assert.Empty(result.Alimentos);
    }

    [Theory]
    [InlineData("gemini-3.8-flash-tts")]
    [InlineData("gemini-3.8-live")]
    [InlineData("gemini-3.1-flash-image")]
    [InlineData("deep-research-preview-04-2026")]
    [InlineData("https://private-key.test/model")]
    public async Task ModelosIncompativeisNaoEnviamImagem(string model)
    {
        var calls = 0;
        using var http = new HttpClient(new Handler((r, ct) => { calls++; return Task.FromResult(Json(Completa)); }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config(model)))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_MODELO_INCOMPATIVEL", ex.Codigo); Assert.Null(ex.Detalhes!.Modelo); Assert.False(ex.Recuperavel); Assert.Equal(0, calls);
    }

    [Fact]
    public async Task OpcoesDeGeracaoConfiguraveisEPadrãoDoProvedorPodeSerUsado()
    {
        var config = Config(); config.ThinkingLevel = null; config.MaxOutputTokens = 2048;
        using var http = new HttpClient(new Handler(async (r, ct) =>
        {
            using var doc = JsonDocument.Parse(await r.Content!.ReadAsStringAsync(ct));
            var generation = doc.RootElement.GetProperty("generation_config");
            Assert.False(generation.TryGetProperty("thinking_level", out _)); Assert.Equal(2048, generation.GetProperty("max_output_tokens").GetInt32());
            return Json(Completa);
        }));
        await new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(config)).IdentificarAsync(AlimentacaoTests.Png, "image/png");
    }

    [Theory]
    [InlineData("gemini-3.8-flash", "minimal")]
    [InlineData("gemini-3.5-flash-lite", "invalid")]
    [InlineData("gemini-2.5-flash", "minimal")]
    public async Task NivelIncompativelRecebeFalhaDeConfiguracaoAntesDoEnvio(string model, string level)
    {
        var config = Config(model); config.ThinkingLevel = level;
        using var http = new HttpClient(new Handler((r, ct) => throw new InvalidOperationException("Nao deve enviar")));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(config))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_CONFIGURACAO_INVALIDA", ex.Codigo); Assert.False(ex.Recuperavel);
    }

    [Fact]
    public async Task LimiteRespeitaMaiorEsperaDoHeaderEDoRetryInfo()
    {
        var before = DateTime.UtcNow;
        using var http = new HttpClient(new Handler((r, ct) =>
        {
            var response = Json("""
                {"error":{"code":429,"status":"RESOURCE_EXHAUSTED","details":[{"@type":"type.googleapis.com/google.rpc.RetryInfo","retryDelay":"90.2s"}]}}
                """, 429);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30)); return Task.FromResult(response);
        }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("resource_exhausted", ex.Detalhes!.CodigoProvedor);
        Assert.InRange(ex.Detalhes.TentarNovamenteEmUtc!.Value, before.AddSeconds(91), DateTime.UtcNow.AddSeconds(91));
    }

    [Fact]
    public async Task RetryAfterDataEFormatoInteractionsSaoReconhecidos()
    {
        var deadline = DateTimeOffset.UtcNow.AddSeconds(70);
        using var http = new HttpClient(new Handler((r, ct) =>
        {
            var response = Json("{\"error\":{\"code\":\"too_many_requests\",\"message\":\"private\"}}", 429);
            response.Headers.RetryAfter = new RetryConditionHeaderValue(deadline); return Task.FromResult(response);
        }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_LIMITE", ex.Codigo); Assert.Equal("too_many_requests", ex.Detalhes!.CodigoProvedor);
        Assert.InRange(ex.Detalhes.TentarNovamenteEmUtc!.Value, deadline.UtcDateTime.AddSeconds(-1), deadline.UtcDateTime.AddSeconds(2));
    }

    [Theory]
    [InlineData("{\"error\":{\"code\":\"quota_exceeded\"}}", "GEMINI_COTA_DIARIA", true)]
    [InlineData("{\"error\":{\"code\":429,\"message\":\"Quota exceeded: limit: 0\"}}", "GEMINI_COTA_INDISPONIVEL", false)]
    [InlineData("{\"error\":{\"code\":429,\"details\":[{\"@type\":\"type.googleapis.com/google.rpc.QuotaFailure\",\"violations\":[{\"quotaId\":\"RequestsPerDay\"}]}]}}", "GEMINI_COTA_DIARIA", true)]
    public async Task CotasNaoSaoConfundidasComLimiteDeMinutos(string body, string codigo, bool recuperavel)
    {
        using var http = new HttpClient(new Handler((r, ct) => Task.FromResult(Json(body, 429))));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal(codigo, ex.Codigo); Assert.Equal(recuperavel, ex.Recuperavel); Assert.Null(ex.Detalhes!.TentarNovamenteEmUtc);
    }

    [Theory]
    [InlineData("{\"error\":{\"status\":\"FAILED_PRECONDITION\"}}", "GEMINI_PRECONDICAO")]
    [InlineData("{\"error\":{\"details\":[{\"@type\":\"type.googleapis.com/google.rpc.ErrorInfo\",\"reason\":\"API_KEY_INVALID\"}]}}", "GEMINI_CREDENCIAIS")]
    public async Task ErrosDePlanoEChaveEm400SaoClassificados(string body, string codigo)
    {
        using var http = new HttpClient(new Handler((r, ct) => Task.FromResult(Json(body, 400))));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal(codigo, ex.Codigo); Assert.False(ex.Recuperavel);
    }

    [Theory]
    [InlineData("{\"status\":\"failed\",\"error\":{\"code\":\"content_blocked\"}}", "GEMINI_CONTEUDO_BLOQUEADO")]
    [InlineData("{\"status\":\"completed\",\"steps\":[{\"type\":\"model_output\",\"content\":[{\"type\":\"refusal\"}]}]}", "GEMINI_CONTEUDO_BLOQUEADO")]
    [InlineData("{\"status\":\"in_progress\"}", "GEMINI_RESPOSTA_INCOMPLETA")]
    [InlineData("{\"status\":\"completed\",\"steps\":[]}", "GEMINI_RESPOSTA_INCOMPLETA")]
    [InlineData("[]", "GEMINI_JSON_INVALIDO")]
    public async Task FalhasDeGeracaoNaoViraramAnaliseVazia(string body, string codigo)
    {
        using var http = new HttpClient(new Handler((r, ct) => Task.FromResult(Json(body))));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal(codigo, ex.Codigo); Assert.Equal("gemini-3.5-flash-lite", ex.Detalhes!.Modelo);
    }

    [Fact]
    public async Task FalhaDeRedeNaoExibeMensagemPrivada()
    {
        using var http = new HttpClient(new Handler((r, ct) => throw new HttpRequestException("dummy-private-key private-url")));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_REDE", ex.Codigo); Assert.Null(ex.InnerException); Assert.Null(ex.Detalhes!.StatusHttpProvedor);
        Assert.DoesNotContain("dummy-private-key", JsonSerializer.Serialize(ex.Detalhes));
    }

    [Fact]
    public async Task CancelamentoDoWorkerNaoEVendidoComoTimeoutDoGemini()
    {
        using var cancellation = new CancellationTokenSource();
        using var http = new HttpClient(new Handler(async (r, ct) => { cancellation.Cancel(); await Task.Delay(10000, ct); return Json(Completa); }));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(Config()))
            .IdentificarAsync(AlimentacaoTests.Png, "image/png", cancellation.Token));
    }
}
