using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public sealed class GeminiRealFactAttribute : FactAttribute
{
    public GeminiRealFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("MOVEMIND_REAL_PROVIDERS") != "true")
            Skip = "Teste real opt-in: usa Gemini configurado, imagem MOVEMIND_REAL_IMAGE e somente movemind_temp1.";
    }
}

[Collection("AlimentacaoSqlServer")]
public class GeminiV2RealTests
{
    private sealed class Diagnostico(string chave) : DelegatingHandler(new HttpClientHandler())
    {
        public int Chamadas;
        public string? ErroSeguro;
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Chamadas++;
            var response = await base.SendAsync(request, token);
            if (!response.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(token));
                var message = doc.RootElement.GetProperty("error").GetProperty("message").GetString() ?? "";
                message = message.Replace(chave, "[credencial]");
                message = Regex.Replace(message, @"https?://\S+|[A-Za-z0-9/+]{80,}={0,2}", "[omitido]");
                ErroSeguro = ((int)response.StatusCode) + ": " + message[..Math.Min(500, message.Length)];
            }
            return response;
        }
    }
    [GeminiRealFact]
    public async Task FotoCatalogoCorrelacaoEEstimativaUsamProtocoloReal()
    {
        var api = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../MoveMind.API"));
        var config = new ConfigurationBuilder().SetBasePath(api).AddJsonFile("appsettings.json").AddJsonFile("appsettings.Development.json", true).Build();
        var options = config.GetSection("Gemini").Get<GeminiOptions>()!;
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ?? config.GetConnectionString("Development")!;
        Assert.Equal("movemind_temp1", new SqlConnectionStringBuilder(connection).InitialCatalog);
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
        using var handler = new Diagnostico(options.ApiKey); using var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        var gemini = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(options));
        var image = await File.ReadAllBytesAsync(Environment.GetEnvironmentVariable("MOVEMIND_REAL_IMAGE")!);
        var session = await gemini.IdentificarAsync2(image, "image/jpeg");
        Assert.NotEmpty(session.Alimentos);
        var candidatos = await new AlimentoService(context).SugerirEmLoteAsync2(session.Alimentos, 15);
        var correlacao = await gemini.CorrelacionarAsync2(session, candidatos);
        Assert.Equal(session.Alimentos.Length, correlacao.Itens.Length);
        // Exercicio explicito do protocolo da terceira etapa; inclui todos os itens em um unico lote.
        try
        {
            var estimates = await gemini.EstimarNutrientesAsync2(session, session.Alimentos.Select(a => a.ItemId).ToArray());
            Assert.Equal(session.Alimentos.Length, estimates.Length);
        }
        catch (Exception) { Assert.Fail("Gemini terceira etapa: " + handler.ErroSeguro); }
        Assert.Equal(3, handler.Chamadas);
    }
}
