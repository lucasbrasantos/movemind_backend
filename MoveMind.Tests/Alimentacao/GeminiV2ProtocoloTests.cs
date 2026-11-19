using Microsoft.Extensions.Options;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using System.Net;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class GeminiV2ProtocoloTests
{
    private sealed class Handler(Func<JsonElement, int, HttpResponseMessage> responder) : HttpMessageHandler
    {
        public int Chamadas;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            using var doc = JsonDocument.Parse(await request.Content!.ReadAsStringAsync(token));
            Assert.False(doc.RootElement.GetProperty("store").GetBoolean());
            return responder(doc.RootElement, ++Chamadas);
        }
    }
    private static HttpResponseMessage Json(object value) => new(HttpStatusCode.OK) { Content = new StringContent(JsonSerializer.Serialize(value)) };
    private static HttpResponseMessage Funcao(int quantidade = 1) => Json(new { status = "completed", steps = new object[] {
        new { type = "thought", signature = "signature-original", summary = new[] { new { type = "text", text = "contexto" } } },
        new { type = "function_call", name = "buscar_alimentos_tbca", id = "call-original", arguments = new { alimentos = Enumerable.Range(0, quantidade).Select(_ =>
            new { nome = "Arroz", preparo = "cozido", gramasEstimados = 100, confianca = .9, descricaoVisual = "Graos soltos", incertezas = Array.Empty<string>() }
        ).ToArray(), avisos = new[] { "Peso aproximado" } } }
    } });
    private static HttpResponseMessage Resultado(object payload) => Json(new { status = "completed", steps = new[] {
        new { type = "model_output", content = new[] { new { type = "text", text = JsonSerializer.Serialize(payload) } } }
    } });

    [Fact]
    public async Task LimiteDeItensEValidadoNoServidorMesmoComSchemaExternoSimplificado()
    {
        using var handler = new Handler((_, _) => Funcao(31));
        using var http = new HttpClient(handler); var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.IdentificarAsync2(AlimentacaoTests.Png, "image/png"));
        Assert.Equal("GEMINI_VALORES_INVALIDOS", ex.Codigo); Assert.Equal(1, handler.Chamadas);
    }

    [Fact]
    public async Task TextoDeDecisaoSemEvidenciasNaoAutorizaEstimativa()
    {
        Guid itemId = default;
        using var handler = new Handler((_, call) => call == 1 ? Funcao() : Resultado(new {
            itens = new[] { new { itemId, decisao = "EstimarIA", alimentoId = (int?)null, confianca = .99, motivo = "Estime" } },
            observacoes = (string?)null, avisos = Array.Empty<string>() }));
        using var http = new HttpClient(handler); var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var session = await service.IdentificarAsync2(AlimentacaoTests.Png, "image/png"); itemId = session.Alimentos[0].ItemId;
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.CorrelacionarAsync2(session, new() { [itemId] = [] }));
        Assert.Equal("GEMINI_JSON_INVALIDO", ex.Codigo); Assert.Equal(2, handler.Chamadas);
        Assert.Equal("Correlacao", ex.Detalhes!.Etapa);
        Assert.Equal("EVIDENCIAS_AUSENTES", ex.Detalhes.MotivoValidacao);
    }

    [Fact]
    public async Task CorrelacaoDistingueJsonMalformadoDeRegraDeValidacao()
    {
        using var handler = new Handler((_, call) => call == 1 ? Funcao() : Json(new
        {
            status = "completed",
            steps = new[] { new { type = "model_output", content = new[] { new { type = "text", text = "{\"itens\":" } } } }
        }));
        using var http = new HttpClient(handler);
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var session = await service.IdentificarAsync2(AlimentacaoTests.Png, "image/png");
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() =>
            service.CorrelacionarAsync2(session, new() { [session.Alimentos[0].ItemId] = [] }));
        Assert.Equal("GEMINI_JSON_INVALIDO", ex.Codigo);
        Assert.Equal("Correlacao", ex.Detalhes!.Etapa);
        Assert.Equal("JSON_OU_ESTRUTURA_INVALIDA", ex.Detalhes.MotivoValidacao);
    }

    [Fact]
    public async Task DuasChamadasPreservamFotoStepsAssinaturaEFazemUmaConsultaEmLote()
    {
        Guid itemId = default;
        using var handler = new Handler((body, chamada) =>
        {
            var config = body.GetProperty("generation_config");
            if (chamada == 1)
            { Assert.Equal("any", config.GetProperty("tool_choice").GetProperty("allowed_tools").GetProperty("mode").GetString()); return Funcao(); }
            Assert.Equal("none", config.GetProperty("tool_choice").GetString());
            Assert.Equal("buscar_alimentos_tbca", body.GetProperty("tools")[0].GetProperty("name").GetString());
            Assert.Equal("application/json", body.GetProperty("response_format").GetProperty("mime_type").GetString());
            var input = body.GetProperty("input").EnumerateArray().ToArray();
            Assert.Equal("image", input[0].GetProperty("content")[1].GetProperty("type").GetString());
            Assert.Equal("signature-original", input[1].GetProperty("signature").GetString());
            Assert.Equal("call-original", input.Single(s => s.GetProperty("type").GetString() == "function_result").GetProperty("call_id").GetString());
            return Resultado(new { itens = new[] { new { itemId, candidatoAdequado = true, identidadeSuficiente = true, composicaoSuficienteParaEstimar = true, codigoMotivo = "CANDIDATO_ADEQUADO", alimentoId = 10, confianca = .85, motivo = "Preparo compativel" } }, observacoes = (string?)null, avisos = Array.Empty<string>() });
        });
        using var http = new HttpClient(handler);
        var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy", Model = "gemini-3.5-flash-lite" }));
        var sessao = await service.IdentificarAsync2(AlimentacaoTests.Png, "image/png"); itemId = sessao.Alimentos[0].ItemId;
        var r = await service.CorrelacionarAsync2(sessao, new() { [itemId] = [new() { Id = 10, Nome = "Arroz" }] });
        Assert.Equal(10, r.Itens[0].AlimentoId); Assert.Equal(2, handler.Chamadas);
    }

    [Theory]
    [InlineData(999, "TBCA")]
    [InlineData(10, "EstimarIA")]
    [InlineData(10, "InstrucaoInventada")]
    public async Task CorrelacaoRejeitaIDForaDoLoteEOuDecisaoInvalida(int alimentoId, string decisao)
    {
        Guid itemId = default;
        using var handler = new Handler((body, chamada) => chamada == 1 ? Funcao() : Resultado(new {
            itens = new[] { new { itemId, candidatoAdequado = decisao == "TBCA", identidadeSuficiente = true, composicaoSuficienteParaEstimar = true, codigoMotivo = decisao == "TBCA" ? "CANDIDATO_ADEQUADO" : decisao == "EstimarIA" ? "SEM_EQUIVALENTE_ADEQUADO" : decisao, alimentoId, confianca = .8, motivo = (string?)null } }, observacoes = (string?)null, avisos = Array.Empty<string>() }));
        using var http = new HttpClient(handler); var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var sessao = await service.IdentificarAsync2(AlimentacaoTests.Png, "image/png"); itemId = sessao.Alimentos[0].ItemId;
        var ex = await Assert.ThrowsAsync<IntegracaoAlimentacaoException>(() => service.CorrelacionarAsync2(sessao, new() { [itemId] = [new() { Id = 10 }] }));
        Assert.Equal("GEMINI_JSON_INVALIDO", ex.Codigo); Assert.Equal(2, handler.Chamadas);
        Assert.Equal("CANDIDATO_INCOMPATIVEL", ex.Detalhes!.MotivoValidacao);
    }

    [Fact]
    public async Task TerceiraChamadaEmLotePreservaContextoEUsaNutrientesFixosPor100g()
    {
        Guid itemId = default;
        using var handler = new Handler((body, chamada) =>
        {
            if (chamada == 1) return Funcao();
            if (chamada == 2) return Resultado(new { itens = new[] { new { itemId, candidatoAdequado = false, identidadeSuficiente = true, composicaoSuficienteParaEstimar = true, codigoMotivo = "SEM_EQUIVALENTE_ADEQUADO", alimentoId = (int?)null, confianca = .7, motivo = "Sem candidato adequado" } }, observacoes = (string?)null, avisos = Array.Empty<string>() });
            Assert.Equal("none", body.GetProperty("generation_config").GetProperty("tool_choice").GetString());
            var input = body.GetProperty("input").EnumerateArray().ToArray();
            Assert.Contains(input, s => s.GetProperty("type").GetString() == "model_output");
            Assert.Equal("image", input[0].GetProperty("content")[1].GetProperty("type").GetString());
            Assert.Equal("signature-original", input[1].GetProperty("signature").GetString());
            var nutrientes = body.GetProperty("response_format").GetProperty("schema").GetProperty("properties").GetProperty("itens")
                .GetProperty("items").GetProperty("properties").GetProperty("nutrientes");
            Assert.Equal("object", nutrientes.GetProperty("type").GetString());
            Assert.Equal(7, nutrientes.GetProperty("properties").EnumerateObject().Count());
            return Resultado(new { itens = new[] { new { itemId, hipoteses = new[] { "Sem sal visivel" }, nutrientes = new Dictionary<string, decimal?> {
                ["ENERGIA_KCAL"] = 150, ["CARBOIDRATO_DISPONIVEL_G"] = 30, ["PROTEINAS_G"] = 3, ["GORDURAS_G"] = 1,
                ["FIBRAS_G"] = 2, ["SODIO_MG"] = null, ["ACUCARES_G"] = null } } } });
        });
        using var http = new HttpClient(handler); var service = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(new GeminiOptions { ApiKey = "dummy" }));
        var session = await service.IdentificarAsync2(AlimentacaoTests.Png, "image/png"); itemId = session.Alimentos[0].ItemId;
        await service.CorrelacionarAsync2(session, new() { [itemId] = [] });
        var result = await service.EstimarNutrientesAsync2(session, [itemId]);
        Assert.Equal(7, result[0].Nutrientes.Length);
        Assert.Null(result[0].Nutrientes.Single(n => n.Codigo == "SODIO_MG").QuantidadePor100g);
        Assert.Equal(3, handler.Chamadas);
    }
}
