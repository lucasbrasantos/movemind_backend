using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Entities.Registros;
using MoveMind.Tests.Alimentacao;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Saude;

public class MetasAlimentacaoTests
{
    private static ApplicationDbContext Context() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task Seed(ApplicationDbContext context)
    {
        context.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "um", NomeCompleto = "Um" },
            new Usuario { Id = 2, AspNetUserId = "dois", NomeCompleto = "Dois" });
        await context.SaveChangesAsync();
    }

    private static MetaAlimentacaoRequestDTO Input(long versao = 0, DateOnly? inicio = null, decimal? calorias = 2000) => new()
    { Versao = versao, DataInicio = inicio ?? MetaPeriodo.Hoje, CaloriasKcal = calorias };

    [Fact]
    public async Task EstadoInicialNaoInventaMetasENaoPersisteAoConsultar()
    {
        await using var db = Context(); await Seed(db);
        var result = (await new MetaAlimentacaoService(db).ObterAsync(1)).Data!;
        Assert.Equal(0, result.Versao); Assert.Null(result.Vigente); Assert.Null(result.Aplicavel); Assert.Null(result.Agendada);
        Assert.Empty(db.ConfiguracoesMetaAlimentacao); Assert.Empty(db.MetasAlimentacao);
        Assert.False((await new MetaAlimentacaoService(db).ObterAsync(99)).Success);
    }

    [Fact]
    public async Task AlvosSaoIndependentesERemocaoNaoRestauraValoresAnteriores()
    {
        await using var db = Context(); await Seed(db); var service = new MetaAlimentacaoService(db);
        var primeira = Input(); primeira.ProteinasG = 120;
        var saved = (await service.SalvarAsync(1, primeira)).Data!;
        Assert.Equal(1, saved.Versao); Assert.Equal(120m, saved.Vigente!.ProteinasG); Assert.Null(saved.Vigente.GordurasG);
        var removida = (await service.SalvarAsync(1, Input(1, calorias: null))).Data!;
        Assert.Equal(2, removida.Versao); Assert.Null(removida.Vigente!.CaloriasKcal); Assert.Null(removida.Vigente.ProteinasG);
        Assert.Null((await service.ObterAsync(1, MetaPeriodo.Hoje.AddDays(20))).Data!.Aplicavel!.CaloriasKcal);
        Assert.Equal(0, (await service.ObterAsync(2)).Data!.Versao);
    }

    [Fact]
    public async Task SalvarHojePreservaFuturoESubstituirFuturoPreservaHistorico()
    {
        await using var db = Context(); await Seed(db); var hoje = MetaPeriodo.Hoje;
        db.ConfiguracoesMetaAlimentacao.Add(new() { UsuarioId = 1, Versao = 1, Periodos =
            [new MetaAlimentacao { UsuarioId = 1, Inicio = hoje.AddDays(-10), CaloriasKcal = 1800 }] });
        await db.SaveChangesAsync(); var service = new MetaAlimentacaoService(db);
        Assert.True((await service.SalvarAsync(1, Input(1, hoje.AddDays(3), 2100))).Success);
        var today = (await service.SalvarAsync(1, Input(2, calorias: 1900))).Data!;
        Assert.Equal(2100m, today.Agendada!.CaloriasKcal); Assert.Equal(hoje.AddDays(2), today.Vigente!.Fim);
        var future = (await service.SalvarAsync(1, Input(3, hoje.AddDays(5), null))).Data!;
        Assert.Equal(hoje.AddDays(4), future.Vigente!.Fim); Assert.Null(future.Agendada!.CaloriasKcal);
        Assert.Equal(1800m, (await service.ObterAsync(1, hoje.AddDays(-1))).Data!.Aplicavel!.CaloriasKcal);
        Assert.Equal(1900m, (await service.ObterAsync(1, hoje.AddDays(4))).Data!.Aplicavel!.CaloriasKcal);
        Assert.Null((await service.ObterAsync(1, hoje.AddDays(5))).Data!.Aplicavel!.CaloriasKcal);
        Assert.Equal(3, await db.MetasAlimentacao.CountAsync());
    }

    [Fact]
    public async Task SemAlvoVigenteAgendamentoFuturoNaoInventaConsumoOuAlvoHoje()
    {
        await using var db = Context(); await Seed(db); var service = new MetaAlimentacaoService(db);
        var saved = (await service.SalvarAsync(1, Input(inicio: MetaPeriodo.Hoje.AddDays(1)))).Data!;
        Assert.Null(saved.Vigente); Assert.Null(saved.Aplicavel); Assert.NotNull(saved.Agendada);
        Assert.Equal(2000m, (await service.ObterAsync(1, MetaPeriodo.Hoje.AddDays(1))).Data!.Aplicavel!.CaloriasKcal);
    }

    [Fact]
    public async Task VersaoAntigaConflitaIncluindoPrimeiraConfiguracaoERetornaCodigo()
    {
        await using var db = Context(); await Seed(db); var service = new MetaAlimentacaoService(db);
        Assert.True((await service.SalvarAsync(1, Input())).Success);
        var conflict = await service.SalvarAsync(1, Input(calorias: 800));
        Assert.Equal(ServiceResultType.Conflict, conflict.Type); Assert.Equal("nutrition_goals_conflict", conflict.Code);
        Assert.Equal(2000m, (await service.ObterAsync(1)).Data!.Vigente!.CaloriasKcal);
    }

    [Theory]
    [InlineData(0)] [InlineData(-1)] [InlineData(10.001)]
    public async Task RejeitaAlvosInvalidos(decimal valor)
    {
        await using var db = Context(); await Seed(db);
        Assert.False((await new MetaAlimentacaoService(db).SalvarAsync(1, Input(calorias: valor))).Success);
        Assert.Empty(db.ConfiguracoesMetaAlimentacao);
    }

    [Fact]
    public async Task RejeitaAlteracaoRetroativaEUsuarioInativo()
    {
        await using var db = Context(); await Seed(db); var service = new MetaAlimentacaoService(db);
        Assert.False((await service.SalvarAsync(1, Input(inicio: MetaPeriodo.Hoje.AddDays(-1)))).Success);
        (await db.Usuarios.FindAsync(1))!.Ativo = false; await db.SaveChangesAsync();
        Assert.False((await service.SalvarAsync(1, Input())).Success);
    }

    [Fact]
    public void JsonExigeTodosOsCamposMasAceitaNullExplicito()
    {
        var json = JsonSerializer.Serialize(Input(calorias: null), new JsonSerializerOptions(JsonSerializerDefaults.Web));
        Assert.NotNull(JsonSerializer.Deserialize<MetaAlimentacaoRequestDTO>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        foreach (var campo in new[] { "caloriasKcal", "proteinasG", "carboidratosDisponiveisG", "gordurasG", "versao", "dataInicio" })
        {
            var dictionary = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(json)!;
            dictionary.Remove(campo);
            Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<MetaAlimentacaoRequestDTO>(JsonSerializer.Serialize(dictionary), new JsonSerializerOptions(JsonSerializerDefaults.Web)));
        }
    }

    [Fact]
    public void ProgressoUsaConsumoConhecidoSemLimitarPercentualOuRecalcularEnergia()
    {
        var progress = MetaAlimentacaoService.Progresso(new() { CaloriasKcal = 100, ProteinasG = 50, CarboidratosDisponiveisG = 25 },
            [new TotalNutriente { Codigo = "ENERGIA_KCAL", Quantidade = 150, Completo = true },
             new TotalNutriente { Codigo = "PROTEINAS_G", Quantidade = 20, Completo = false },
             new TotalNutriente { Codigo = "CARBOIDRATO_TOTAL_G", Quantidade = 900, Completo = true }], true);
        Assert.Equal(150m, progress.Calorias.Percentual); Assert.False(progress.Calorias.Parcial);
        Assert.Equal(40m, progress.Proteinas.Percentual); Assert.True(progress.Proteinas.Parcial); Assert.True(progress.Proteinas.PossuiEstimativas);
        Assert.Null(progress.CarboidratosDisponiveis.Consumo); Assert.Null(progress.CarboidratosDisponiveis.Percentual);
        Assert.Null(progress.Gorduras.Alvo); Assert.Null(progress.Gorduras.Percentual);
    }

    [Fact]
    public async Task MetasLegadasPreservamAgendadasDeAguaESonoEmBlocoSeparado()
    {
        await using var db = Context(); await Seed(db);
        await new MetaAlimentacaoService(db).SalvarAsync(1, Input(inicio: MetaPeriodo.Hoje.AddDays(1)));
        var result = (await new MetaHabitoService(db).ObterMetasAsync(1)).Data!;
        Assert.Empty(result.Agendadas); Assert.NotNull(result.Alimentacao!.Agendada);
        Assert.Null(result.Agua); Assert.Null(result.Sono);
    }

    [Fact]
    public async Task ResumoAlimentarAplicaMetaDoDiaConsultadoEPreservaEstimativasEParciais()
    {
        await using var db = Context(); await Seed(db); var hoje = MetaPeriodo.Hoje;
        db.ConfiguracoesMetaAlimentacao.Add(new() { UsuarioId = 1, Versao = 3, Periodos =
            [new() { UsuarioId = 1, Inicio = hoje.AddDays(-2), Fim = hoje.AddDays(-1), CaloriasKcal = 100, ProteinasG = 20 },
             new() { UsuarioId = 1, Inicio = hoje, CaloriasKcal = 200 }] });
        db.RegistrosRefeicao.Add(new RegistroRefeicao { UsuarioId = 1, DataHoraRegistro = hoje.AddDays(-1).ToDateTime(new TimeOnly(12, 0)),
            Itens = [new RegistroRefeicaoItem { FonteDados = "IAEstimada", Calorias = 150, Proteinas = 10 },
                     new RegistroRefeicaoItem { Calorias = 20 }] });
        await db.SaveChangesAsync();
        var service = new RegistroRefeicaoService(db, new AlimentoService(db), new AlimentacaoTests.Storage());
        var ontem = (await service.ResumoDiarioAsync(1, hoje.AddDays(-1))).Data!;
        Assert.Equal(100m, ontem.MetasAlimentares!.CaloriasKcal);
        Assert.Equal(170m, ontem.ProgressoAlimentar!.Calorias.Percentual);
        Assert.True(ontem.PossuiEstimativas); Assert.True(ontem.ProgressoAlimentar.Proteinas.Parcial);
        Assert.Equal(50m, ontem.ProgressoAlimentar.Proteinas.Percentual);
        var atual = (await service.ResumoDiarioAsync(1, hoje)).Data!;
        Assert.Equal(200m, atual.MetasAlimentares!.CaloriasKcal);
        Assert.Null(atual.ProgressoAlimentar!.Calorias.Consumo); Assert.Null(atual.ProgressoAlimentar.Calorias.Percentual);
        Assert.Null((await service.ResumoDiarioAsync(2, hoje.AddDays(-1))).Data!.MetasAlimentares);
    }
}
