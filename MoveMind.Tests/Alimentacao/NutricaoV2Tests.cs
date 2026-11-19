using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class NutricaoV2Tests
{
    private sealed class IA : IIdentificacaoImagemRefeicaoService
    {
        public bool Configurado => true;
        public int Chamadas;
        public string? FalharEtapa;
        public bool Estimar;
        public Func<AlimentoImagem2, DecisaoCorrelacaoImagem2>? Evidencias;
        public Func<Task>? DepoisCorrelacao;
        public AlimentoImagem2[] Alimentos = [new() { Nome = "Abacate", GramasEstimados = 150, Confianca = .9m }];
        public Task<IdentificacaoImagemRefeicao> IdentificarAsync(byte[] i, string t, CancellationToken ct = default) => throw new InvalidOperationException("Legado nao deve ser chamado.");
        public Task<SessaoIdentificacaoImagem2> IdentificarAsync2(byte[] i, string t, CancellationToken ct = default)
        { Chamadas++; if (FalharEtapa == "Identificacao") throw new IntegracaoAlimentacaoException("GEMINI_LIMITE"); return Task.FromResult(new SessaoIdentificacaoImagem2 { Modelo = "fake", Alimentos = Alimentos }); }
        public async Task<ResultadoCorrelacaoImagem2> CorrelacionarAsync2(SessaoIdentificacaoImagem2 s, Dictionary<Guid, AlimentoSugestaoDTO[]> candidatos, CancellationToken ct = default)
        {
            Chamadas++; if (FalharEtapa == "Correlacao") throw new IntegracaoAlimentacaoException("GEMINI_INDISPONIVEL");
            if (DepoisCorrelacao is not null) await DepoisCorrelacao();
            return new() { Itens = s.Alimentos.Select(a => Evidencias?.Invoke(a) ?? new DecisaoCorrelacaoImagem2 { ItemId = a.ItemId,
                CandidatoAdequado = !Estimar && candidatos[a.ItemId].Length > 0, IdentidadeSuficiente = true,
                ComposicaoSuficienteParaEstimar = Estimar, CodigoMotivo = Estimar ? "SEM_EQUIVALENTE_ADEQUADO" : candidatos[a.ItemId].Length > 0 ? "CANDIDATO_ADEQUADO" : "COMPOSICAO_INSUFICIENTE",
                AlimentoId = Estimar ? null : candidatos[a.ItemId].FirstOrDefault()?.Id, Confianca = .8m }).ToArray() };
        }
        public Task<EstimativaNutrientesImagem2[]> EstimarNutrientesAsync2(SessaoIdentificacaoImagem2 s, Guid[] ids, CancellationToken ct = default)
        {
            Chamadas++; if (FalharEtapa == "Estimativa") throw new IntegracaoAlimentacaoException("GEMINI_LIMITE");
            return Task.FromResult(ids.Select(id => new EstimativaNutrientesImagem2 { ItemId = id,
                Hipoteses = ["Receita aproximada"], Nutrientes = [new() { Codigo = "ENERGIA_KCAL", QuantidadePor100g = 120 }] }).ToArray());
        }
    }
    private static AnaliseRefeicaoService Service(AlimentacaoTests.Fixture f, IA ia, bool estimativa = true) => new(f.Context, f.Fotos, ia, f.Catalogo,
        Options.Create(new AnaliseRefeicaoOptions { NovoFluxo = new() { EstimativaIAHabilitada = estimativa } }), NullLogger<AnaliseRefeicaoService>.Instance,
        Options.Create(new GeminiOptions { TimeoutSegundos = 60 }), Options.Create(new SupabaseOptions()));

    [Fact]
    public async Task FalhaNaIdentificacaoPreservaMarcadorDaImplementacaoSemExporAlimentos()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { FalharEtapa = "Identificacao" };
        var service = Service(f, ia); var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var response = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal("2.1", response.VersaoImplementacao); Assert.Equal(EstadoAnaliseRefeicao.Falhou, response.Estado); Assert.Empty(response.Alimentos);
    }

    [Fact]
    public async Task MesmoPratoTemTbcaEstimativaERevisaoComUmaTerceiraChamadaSeletiva()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var ia = new IA { Alimentos = [new() { Nome = "Abacate", GramasEstimados = 100 },
            new() { Nome = "Torrada com tomate e queijo", AlimentoBase = "Pao", Forma = "Torrada", IngredientesVisiveis = ["Tomate", "Queijo"], GramasEstimados = 60 },
            new() { Nome = "Mistura indefinida", GramasEstimados = null }] };
        ia.Evidencias = a => new() { ItemId = a.ItemId, CandidatoAdequado = a.Nome == "Abacate", AlimentoId = a.Nome == "Abacate" ? 1 : null,
            IdentidadeSuficiente = a.Nome != "Mistura indefinida", ComposicaoSuficienteParaEstimar = a.Nome != "Mistura indefinida",
            CodigoMotivo = a.Nome == "Abacate" ? "CANDIDATO_ADEQUADO" : a.Nome == "Mistura indefinida" ? "IDENTIDADE_INSUFICIENTE" : "SEM_EQUIVALENTE_ADEQUADO" };
        var service = Service(f, ia); var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var response = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal("2.1", response.VersaoImplementacao); Assert.Equal(3, ia.Chamadas);
        Assert.Equal(new[] { "Identificacao", "Catalogo", "Correlacao", "Estimativa" }, response.EtapasExecutadas);
        Assert.Equal("TBCA", response.Alimentos[0].FonteDados); Assert.False(response.Alimentos[0].EstimativaSolicitada);
        Assert.Equal("IAEstimada", response.Alimentos[1].FonteDados); Assert.True(response.Alimentos[1].EstimativaConcluida);
        Assert.Equal("CONCLUIDA", response.Alimentos[1].MotivoEstimativa); Assert.False(response.Alimentos[1].RequerRevisao);
        Assert.Equal("RevisaoNecessaria", response.Alimentos[2].Decisao); Assert.False(response.Alimentos[2].EstimativaSolicitada);
        Assert.True(response.ResultadoParcial); Assert.Empty(f.Context.RegistrosRefeicao);
    }

    [Fact]
    public async Task FlagDesativadaInformaPorqueNaoHouveTerceiraChamada()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { Estimar = true };
        var service = Service(f, ia, false); var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var item = Assert.Single((await service.ObterAsync(1, id)).Data!.Alimentos);
        Assert.Equal(2, ia.Chamadas); Assert.Equal("DESABILITADA", item.MotivoEstimativa); Assert.False(item.EstimativaSolicitada); Assert.True(item.RequerRevisao);
    }

    [Fact]
    public async Task FalhaDeIndicePreservaIdentificacaoSemSimularAusenciaOuDispararEstimativa()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed();
        var alimento = await f.Context.Alimentos.SingleAsync(); alimento.VersaoIndiceBusca = 0; await f.Context.SaveChangesAsync();
        var ia = new IA { Estimar = true }; var service = Service(f, ia);
        var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var response = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal(1, ia.Chamadas); Assert.Equal("INDICE_CATALOGO_INDISPONIVEL", Assert.Single(response.FalhasEtapas).Codigo);
        Assert.Equal("FALHA_TECNICA", Assert.Single(response.Alimentos).CodigoMotivo);
        Assert.False(response.Alimentos[0].EstimativaSolicitada); Assert.True(response.ResultadoParcial);
    }

    [Fact]
    public async Task ExataAindaCorrelacionaEExibeUmPrincipalSemConfirmar()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA(); var service = Service(f, ia);
        var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var a = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal(2, ia.Chamadas); Assert.Equal(2, a.VersaoFluxo); Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, a.Estado);
        var item = Assert.Single(a.Alimentos); Assert.NotNull(item.AlimentoPrincipal); Assert.Empty(item.Sugestoes);
        Assert.False(item.RequerRevisao); Assert.Empty(f.Context.RegistrosRefeicao);
        Assert.False((await service.AlternativasAsync(2, id, item.ItemId!.Value)).Success);
        Assert.Empty((await service.AlternativasAsync(1, id, item.ItemId!.Value)).Data!);
    }

    [Fact]
    public async Task EstimativasEmLoteConfirmamServidorEConservamProvenienciaAoEditar()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { Estimar = true,
            Alimentos = [new() { Nome = "Prato caseiro", GramasEstimados = 150 }, new() { Nome = "Outro prato", GramasEstimados = 50 }] };
        var service = Service(f, ia); var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var a = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal(3, ia.Chamadas); Assert.All(a.Alimentos, i => Assert.Equal("IAEstimada", i.FonteDados));
        var request = new RegistroRefeicaoRequestDTO { IdRequisicao = Guid.NewGuid(), AnaliseId = id, Descricao = "Prato",
            Itens = a.Alimentos.Select(i => new RefeicaoItemRequestDTO { AnaliseItemId = i.ItemId, Gramas = i.GramasEstimados!.Value }).ToArray() };
        Assert.False((await f.Refeicoes.PreviaAsync(2, request)).Success);
        Assert.Equal(240, (await f.Refeicoes.PreviaAsync(1, request)).Data!.Totais[0].Quantidade);
        var criado = (await f.Refeicoes.CriarAsync(1, request)).Data!;
        Assert.True(criado.PossuiEstimativas); Assert.False(criado.TotaisCompletos);
        Assert.Equal(criado.Id, (await f.Refeicoes.CriarAsync(1, request)).Data!.Id);
        request.Itens[0].Gramas++; Assert.False((await f.Refeicoes.CriarAsync(1, request)).Success);
        var row = await f.Context.RegistrosRefeicaoItem.FirstAsync(); var proveniencia = row.ProvenienciaJson;
        var edit = new RegistroRefeicaoEdicaoRequestDTO { Versao = criado.Versao, Descricao = "Prato",
            Itens = criado.Itens.Select(i => new RefeicaoItemRequestDTO { Id = i.Id, Descricao = i.Descricao, Gramas = i.Gramas + 100 }).ToArray() };
        var atualizado = await f.Refeicoes.AtualizarAsync(1, criado.Id, edit); Assert.True(atualizado.Success);
        Assert.Equal(480, atualizado.Data!.Totais[0].Quantidade); Assert.True(atualizado.Data.PossuiEstimativas);
        Assert.Equal(proveniencia, (await f.Context.RegistrosRefeicaoItem.OrderBy(i => i.Id).FirstAsync()).ProvenienciaJson);
    }

    [Fact]
    public async Task EstimativaNaoAceitaValoresDoClienteEConversaoManualRemoveProveniencia()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { Estimar = true }; var service = Service(f, ia);
        var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var a = (await service.ObterAsync(1, id)).Data!;
        var request = new RegistroRefeicaoRequestDTO { IdRequisicao = Guid.NewGuid(), AnaliseId = id, Descricao = "QA",
            Itens = [new() { AnaliseItemId = a.Alimentos[0].ItemId, Gramas = 100, NutrientesManuaisPor100g = [] }] };
        Assert.False((await f.Refeicoes.CriarAsync(1, request)).Success);
        request.Itens[0].NutrientesManuaisPor100g = null; var meal = (await f.Refeicoes.CriarAsync(1, request)).Data!;
        var edit = new RegistroRefeicaoEdicaoRequestDTO { Versao = meal.Versao, Descricao = "QA",
            Itens = [new() { Id = meal.Itens[0].Id, Gramas = 100, Descricao = "Manual", NutrientesManuaisPor100g = [] }] };
        var atualizado = await f.Refeicoes.AtualizarAsync(1, meal.Id, edit); Assert.True(atualizado.Success);
        Assert.False(atualizado.Data!.PossuiEstimativas); Assert.Equal("Manual", atualizado.Data.Itens[0].FonteDados);
        Assert.Null((await f.Context.RegistrosRefeicaoItem.SingleAsync()).ProvenienciaJson);
    }

    [Fact]
    public void HashDeConfirmacaoLegadaNaoMudaComNovoCampoAusente()
    {
        var id = Guid.Parse("a4b96634-8a5a-4b9c-88fb-9e137141670a"); var date = new DateTime(2026, 10, 8, 12, 0, 0);
        var r = new RegistroRefeicaoRequestDTO { IdRequisicao = id, Descricao = "Prato", DataHoraRegistro = date,
            Itens = [new() { AlimentoId = 10, Gramas = 100 }] };
        var anterior = new { AnaliseId = (int?)null, DataHoraRegistro = (DateTime?)date, Descricao = "Prato", Categoria = (string?)null,
            Observacoes = (string?)null, Itens = new[] { new { Id = (int?)null, AlimentoId = (int?)10, Descricao = (string?)null,
                Gramas = 100m, NutrientesManuaisPor100g = (NutrienteManualRequestDTO[]?)null, Observacoes = (string?)null } } };
        var expected = Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(anterior)));
        var method = typeof(RegistroRefeicaoService).GetMethod("HashRequest", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        Assert.Equal(expected, method.Invoke(null, [r]));
    }

    [Theory]
    [InlineData("Correlacao", 2, "TBCA")]
    [InlineData("Estimativa", 3, null)]
    public async Task FalhaPorEtapaPreservaResultadoSemRetry(string etapa, int chamadas, string? fonte)
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { FalharEtapa = etapa, Estimar = etapa == "Estimativa" };
        var service = Service(f, ia); var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); var a = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal(chamadas, ia.Chamadas); Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, a.Estado);
        Assert.True(a.ResultadoParcial); Assert.Single(a.FalhasEtapas); Assert.Equal(fonte, a.Alimentos[0].FonteDados);
    }

    [Fact]
    public async Task CancelamentoDuranteCorrelacaoImpedeEstimativaEResultadoTardio()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { Estimar = true }; var service = Service(f, ia);
        var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        ia.DepoisCorrelacao = async () => { await using var outro = new ApplicationDbContext(f.Options); await f.Service(outro).CancelarAsync(1, id); };
        await service.ProcessarProximaAsync2(); var a = (await service.ObterAsync(1, id)).Data!;
        Assert.Equal(2, ia.Chamadas); Assert.Equal(EstadoAnaliseRefeicao.Cancelada, a.Estado); Assert.Empty(a.Alimentos);
    }

    [Fact]
    public async Task SemAlimentosUsaUmaChamadaEDeadlineNovoNaoUsaLimiteLegado()
    {
        await using var f = new AlimentacaoTests.Fixture(); await f.Seed(); var ia = new IA { Alimentos = [] }; var service = Service(f, ia);
        var id = (await service.CriarAsync(1, Guid.NewGuid(), AlimentacaoTests.Png, "image/png")).Data!.Id;
        await service.ProcessarProximaAsync2(); Assert.Equal(1, ia.Chamadas);
        var row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); row.Estado = EstadoAnaliseRefeicao.Processando;
        row.IniciadaEmUtc = DateTime.UtcNow.AddMinutes(-5); row.ProcessamentoExpiraEmUtc = DateTime.UtcNow.AddMinutes(1); await f.Context.SaveChangesAsync();
        await service.ManutencaoAsync(); Assert.Equal(EstadoAnaliseRefeicao.Processando, (await service.ObterAsync(1, id)).Data!.Estado);
        row = await f.Context.AnalisesImagemRefeicao.SingleAsync(); row.ProcessamentoExpiraEmUtc = DateTime.UtcNow.AddSeconds(-1); await f.Context.SaveChangesAsync();
        await service.ManutencaoAsync(); Assert.Equal("PROCESSAMENTO_INTERROMPIDO", (await service.ObterAsync(1, id)).Data!.CodigoFalha);
    }

    [Theory]
    [InlineData("GORDURAS_G", 101)]
    [InlineData("ENERGIA_KCAL", 1001)]
    [InlineData("SODIO_MG", -1)]
    [InlineData("ENERGIA_KJ", 100)]
    public void EstimativaRejeitaUnidadeCodigoEValoresImpossiveis(string codigo, decimal valor)
        => Assert.False(RefeicaoSugestoes.ValidarEstimativa(new Dictionary<string, decimal?> { [codigo] = valor }));

    [Theory]
    [InlineData(7, "Café da manhã")]
    [InlineData(12, "Almoço")]
    [InlineData(16, "Lanche")]
    [InlineData(20, "Jantar")]
    [InlineData(0, "Ceia")]
    public void CategoriaPorHorarioCivil(int hora, string categoria) => Assert.Equal(categoria, RefeicaoSugestoes.Categoria(new DateTime(2026, 10, 9, hora, 0, 0)));

    [Fact]
    public async Task DatasetEHashesDeTodosComponentesCorrespondemAoPython()
    {
        using var expected = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "Alimentacao/Data/TbcaContratoPython.json")));
        var file = Path.Combine(AppContext.BaseDirectory, "Data/TBCA/alimentos_tbca.jsonl.gz");
        await using (var s = new GZipStream(File.OpenRead(file), CompressionMode.Decompress))
            Assert.Equal(expected.RootElement.GetProperty("hashArquivo").GetString(), Convert.ToHexString(await SHA256.HashDataAsync(s)).ToLowerInvariant());
        using var stream = new GZipStream(File.OpenRead(file), CompressionMode.Decompress); using var reader = new StreamReader(stream);
        using var hashes = IncrementalHash.CreateHash(HashAlgorithmName.SHA256); var count = 0; var nutrientes = 0;
        while (await reader.ReadLineAsync() is { } line)
        {
            var food = TbcaJsonlPerfil.Ler(line); count++; nutrientes += food.Componentes.Length;
            var partes = new[] { food.Hash }.Concat(food.Componentes.SelectMany(c => new[] { c.Hash, c.HashRelacao }));
            hashes.AppendData(Encoding.UTF8.GetBytes(string.Join("\n", partes) + "\n"));
            if (count == 1)
            {
                Assert.Equal(expected.RootElement.GetProperty("primeiro").GetProperty("hash").GetString(), food.Hash);
                Assert.Equal(41, food.Componentes.Length); Assert.Equal(4, food.Componentes.Count(n => n.Trace));
                Assert.Equal(6.21m, food.Componentes.Single(n => n.Codigo == "TBCA_GORDURAS_G").Valor);
                Assert.Equal(expected.RootElement.GetProperty("primeiro").GetProperty("primeiraRelacaoHash").GetString(), food.Componentes[0].HashRelacao);
            }
        }
        Assert.Equal(5869, count); Assert.Equal(240855, nutrientes);
        Assert.Equal(expected.RootElement.GetProperty("hashesAgregados").GetString(), Convert.ToHexString(hashes.GetHashAndReset()).ToLowerInvariant());
    }
}
