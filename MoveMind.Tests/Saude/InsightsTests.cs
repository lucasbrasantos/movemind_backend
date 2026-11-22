using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Saude;

public class InsightsTests
{
    // 18/11 em UTC ainda é 17/11 em Brasília.
    private sealed class Relogio : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 11, 18, 1, 0, 0, TimeSpan.Zero);
    }

    [Fact]
    public async Task AguaUsaDiaCivilDiasComRegistroEMetaVigente()
    {
        await using var db = CriarContexto();
        db.RegistrosAgua.AddRange(Agua(1, 10, 1500), Agua(1, 11, 2000),
            Agua(1, 12, 2500), Agua(1, 17, 500), Agua(2, 13, 9000));
        db.MetasHabito.AddRange(MetaAgua(10, 11, 1.5m, PeriodicidadeMeta.Diaria),
            MetaAgua(12, 16, 3m, PeriodicidadeMeta.Diaria));
        await db.SaveChangesAsync();
        var service = new InsightsService(db, new Relogio());

        var semana = (await service.ObterAguaAsync(1, null, default)).Data!;
        Assert.Equal(new DateOnly(2026, 11, 17), semana.Periodo.DataReferencia);
        Assert.Equal(new DateOnly(2026, 11, 10), semana.Periodo.Inicio);
        Assert.Equal(new DateOnly(2026, 11, 16), semana.Periodo.Fim);
        Assert.Equal(7, semana.Dias.Length);
        Assert.Equal(2000m, semana.Resumo.MediaDiaria);
        Assert.Equal(3, semana.Resumo.DiasComRegistros);
        Assert.Equal(2, semana.DiasComMetaDiariaAlcancada);
        Assert.Equal(1500m, semana.Dias[0].MetaDiaria!.Alvo);
        Assert.Equal(3000m, semana.Dias[2].MetaDiaria!.Alvo);
        Assert.Null(semana.Dias[3].VolumeMl);
        Assert.Equal(0, semana.Dias[3].QuantidadeRegistros);

        var hoje = (await service.ObterAguaAsync(1, "hoje", default)).Data!;
        Assert.Equal(500, Assert.Single(hoje.Dias).VolumeMl);
        Assert.True(hoje.Dias[0].MetaDiaria!.PadraoAplicado);
        var resumo = (await service.ObterResumoAsync(1, "30d", default)).Data!;
        Assert.Equal(30, resumo.Periodo.Fim.DayNumber - resumo.Periodo.Inicio.DayNumber + 1);
        Assert.Equal(2000m, resumo.Agua.MediaDiaria);
        Assert.Null(resumo.Sono.MediaDiaria);
    }

    [Fact]
    public async Task RecomendacoesUsamSeteDiasEncerradosEMetaConfigurada()
    {
        await using var db = CriarContexto();
        db.RegistrosAgua.AddRange(Agua(1, 10, 1000), Agua(1, 11, 2000),
            Agua(1, 12, 2500), Agua(1, 13, 1800), Agua(1, 17, 5000), Agua(2, 14, 9000));
        db.MetasHabito.Add(MetaAgua(11, null, 2m, PeriodicidadeMeta.Diaria));
        await db.SaveChangesAsync();

        var resultado = (await new InsightsService(db, new Relogio())
            .ObterRecomendacoesAsync(1, default)).Data!;

        Assert.Equal(new DateOnly(2026, 11, 10), resultado.Periodo.Inicio);
        Assert.Equal(new DateOnly(2026, 11, 16), resultado.Periodo.Fim);
        Assert.Equal(4, resultado.Agua.Metrica.DiasComRegistros);
        Assert.Equal("2 de 3 dias na meta", resultado.Agua.Destaque);
        Assert.Equal("Acrescente 200 mL em uma pausa", resultado.Agua.Titulo);
        Assert.Contains("pausa da tarde", resultado.Agua.Texto);
        Assert.Null(resultado.Sono.Metrica.MediaDiaria);
        Assert.Equal("Registre seu próximo sono ao acordar", resultado.Sono.Titulo);
        Assert.Equal(0, resultado.Alimentacao.Metrica.DiasComValor);
    }

    [Fact]
    public async Task RecomendacoesSugeremHorarioEProteinaAPartirDosRegistrosComparaveis()
    {
        await using var db = CriarContexto();
        var metaSono = MetaAgua(10, null, 8, PeriodicidadeMeta.Diaria);
        metaSono.TipoHabito = TipoHabito.Sono;
        metaSono.Unidade = "horas";
        db.MetasHabito.Add(metaSono);
        foreach (var inicio in new[] { Data(11, 23).AddMinutes(50), Data(13, 0).AddMinutes(10), Data(15, 0) })
        {
            db.RegistrosSono.Add(new RegistroSono
            {
                UsuarioId = 1, InicioSono = inicio, FimSono = inicio.AddHours(7), DuracaoMinutos = 420
            });
        }

        db.MetasAlimentacao.Add(new MetaAlimentacao { UsuarioId = 1, Inicio = new(2026, 11, 10), ProteinasG = 100 });
        foreach (var dia in new[] { 11, 12, 13 })
            db.RegistrosRefeicao.AddRange(Refeicao(1, dia, Item("A", 40)), Refeicao(1, dia, Item("B", 40)));
        db.RegistrosRefeicao.AddRange(
            Refeicao(1, 14, Item("Parcial", null)), Refeicao(1, 14, Item("Conhecido", 110)),
            Refeicao(1, 15, Item("Única refeição", 110)));
        await db.SaveChangesAsync();

        var resultado = (await new InsightsService(db, new Relogio()).ObterRecomendacoesAsync(1, default)).Data!;

        Assert.Equal("Tente deitar 30 min mais cedo", resultado.Sono.Titulo);
        Assert.Contains("00:00", resultado.Sono.Texto);
        Assert.Contains("23:30", resultado.Sono.Texto);
        Assert.Equal("Inclua cerca de 15 g a mais de proteína", resultado.Alimentacao.Titulo);
        Assert.Equal("0 de 3 dias na meta de proteína", resultado.Alimentacao.Destaque);
    }

    [Fact]
    public async Task RecomendacoesNaoUsamMetaPadraoOuMetaAlimentarQueMudouHoje()
    {
        await using var db = CriarContexto();
        db.RegistrosAgua.AddRange(Agua(1, 11, 1000), Agua(1, 12, 1000), Agua(1, 13, 1000));
        db.MetasAlimentacao.AddRange(
            new MetaAlimentacao { UsuarioId = 1, Inicio = new(2026, 11, 10), Fim = new(2026, 11, 16), ProteinasG = 100 },
            new MetaAlimentacao { UsuarioId = 1, Inicio = new(2026, 11, 17), ProteinasG = 80 });
        foreach (var dia in new[] { 11, 12, 13 })
            db.RegistrosRefeicao.AddRange(Refeicao(1, dia, Item("A", 40)), Refeicao(1, dia, Item("B", 30)));
        await db.SaveChangesAsync();

        var resultado = (await new InsightsService(db, new Relogio()).ObterRecomendacoesAsync(1, default)).Data!;
        Assert.Equal("Defina sua meta de água", resultado.Agua.Titulo);
        Assert.Equal("Confira a proteína da próxima refeição", resultado.Alimentacao.Titulo);
        Assert.Null(resultado.Alimentacao.Destaque);
    }

    [Fact]
    public async Task AguaComMetaSemanalConsideraDiasForaDaJanelaSemSomarHoje()
    {
        await using var db = CriarContexto();
        db.MetasHabito.Add(MetaAgua(8, null, 14, PeriodicidadeMeta.Semanal));
        db.RegistrosAgua.AddRange(Agua(1, 8, 2000), Agua(1, 10, 2500), Agua(1, 16, 1500), Agua(1, 17, 2500));
        await db.SaveChangesAsync();

        var resultado = (await new InsightsService(db, new Relogio()).ObterAguaAsync(1, "7d", default)).Data!;
        Assert.All(resultado.Dias, dia => Assert.Null(dia.MetaDiaria));
        Assert.Equal(0, resultado.DiasComMetaDiariaAlcancada);
        Assert.Equal(2, resultado.Resumo.DiasComValor);
        Assert.Equal(14000m, resultado.PeriodosComMetaSemanal[0].Alvo);
        Assert.Equal(4500m, resultado.PeriodosComMetaSemanal[0].Realizado);
        Assert.Equal(1500m, resultado.PeriodosComMetaSemanal[1].Realizado);
    }

    [Fact]
    public async Task SonoMantemInicioAoCruzarMeiaNoiteESessoesSeparadas()
    {
        await using var db = CriarContexto();
        db.RegistrosSono.AddRange(
            new RegistroSono { UsuarioId = 1, InicioSono = Data(13, 15), FimSono = Data(13, 16), DuracaoMinutos = 60 },
            new RegistroSono { UsuarioId = 1, InicioSono = Data(13, 23), FimSono = Data(14, 7), DuracaoMinutos = 480, QualidadeSono = 4 },
            new RegistroSono { UsuarioId = 1, InicioSono = Data(15, 23), FimSono = Data(16, 6), DuracaoMinutos = 420, QualidadeSono = 3 });
        await db.SaveChangesAsync();

        var resultado = (await new InsightsService(db, new Relogio()).ObterSonoAsync(1, "7d", default)).Data!;
        Assert.Equal(480m, resultado.Resumo.MediaDiaria);
        Assert.Equal(540, resultado.Dias[3].DuracaoMinutos);
        Assert.Equal(2, resultado.Dias[3].Sessoes.Length);
        Assert.Equal(Data(14, 7), resultado.Dias[3].Sessoes[1].FimSono);
        Assert.Null(resultado.Dias[4].DuracaoMinutos);
        Assert.Equal(new[] { 0, 0, 1, 1, 0 }, resultado.ContagemPorQualidade);
        Assert.Equal(1, resultado.SessoesSemAvaliacao);
    }

    [Fact]
    public async Task AlimentacaoDistingueAusenteZeroEEstimativaEUsaMetaDoDia()
    {
        await using var db = CriarContexto();
        db.MetasAlimentacao.AddRange(
            new MetaAlimentacao { UsuarioId = 1, Inicio = new(2026, 11, 10), Fim = new(2026, 11, 12), ProteinasG = 100 },
            new MetaAlimentacao { UsuarioId = 1, Inicio = new(2026, 11, 13), ProteinasG = 110 });
        var estimado = Item("FRANGO", 30);
        estimado.FonteDados = "IAEstimada";
        estimado.Nutrientes.Add(new()
        {
            Codigo = "TBCA_PROTEINAS_G", Nome = "Proteinas", Unidade = "g", Quantidade = 35, FonteDados = "IAEstimada"
        });
        var excluido = Refeicao(1, 14, Item("Frango", 80));
        excluido.ExcluidoEmUtc = new DateTime(2026, 11, 14, 18, 0, 0, DateTimeKind.Utc);
        db.RegistrosRefeicao.AddRange(
            Refeicao(1, 12, Item("Frango", 20), Item("Sem valor", null)),
            Refeicao(1, 13, estimado, Item("Zero conhecido", 0)),
            Refeicao(1, 14, Item("Apenas ausente", null)),
            Refeicao(1, 15, Item("Zero conhecido", 0)),
            Refeicao(2, 13, Item("Nao pertence ao usuario", 90)), excluido);
        await db.SaveChangesAsync();
        var service = new InsightsService(db, new Relogio());

        var resultado = (await service.ObterAlimentacaoAsync(1, "7d", "proteinas_g", default)).Data!;
        Assert.Equal(4, resultado.Resumo.DiasComRegistros);
        Assert.Equal(3, resultado.Resumo.DiasComValor);
        Assert.Equal(18.33m, resultado.Resumo.MediaDiaria);
        Assert.True(resultado.Resumo.Parcial);
        Assert.True(resultado.Resumo.PossuiEstimativas);
        Assert.Equal(100m, resultado.Dias[2].MetaDiaria);
        Assert.True(resultado.Dias[2].Parcial);
        Assert.Equal(110m, resultado.Dias[3].MetaDiaria);
        Assert.Equal(35m, resultado.Dias[3].Valor);
        Assert.False(resultado.Dias[3].Parcial);
        Assert.Null(resultado.Dias[4].Valor);
        Assert.Equal(1, resultado.Dias[4].QuantidadeRefeicoes);
        Assert.Equal(0m, resultado.Dias[5].Valor);
        Assert.Equal(55m, Assert.Single(resultado.PrincipaisFontes).Valor);
        Assert.Equal(ServiceResultType.ValidationError, (await service.ObterAlimentacaoAsync(1, "7d", "invalido", default)).Type);
        Assert.Equal(ServiceResultType.ValidationError, (await service.ObterResumoAsync(1, "14d", default)).Type);
        Assert.Equal(ServiceResultType.NotFound, (await service.ObterResumoAsync(3, "7d", default)).Type);
    }

    private static ApplicationDbContext CriarContexto()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "um", NomeCompleto = "Um" },
            new Usuario { Id = 2, AspNetUserId = "dois", NomeCompleto = "Dois" });
        return db;
    }

    private static DateTime Data(int dia, int hora) => new(2026, 11, dia, hora, 0, 0);

    private static RegistroAgua Agua(int usuario, int dia, int volume) =>
        new() { UsuarioId = usuario, DataHoraRegistro = Data(dia, 12), VolumeMl = volume };

    private static MetaHabito MetaAgua(int inicio, int? fim, decimal alvo, PeriodicidadeMeta periodicidade) => new()
    {
        UsuarioId = 1, TipoHabito = TipoHabito.Agua, Unidade = "litros", ValorAlvo = alvo, Periodicidade = periodicidade,
        DataInicioVigencia = MetaPeriodo.ParaUtc(new(2026, 11, inicio)),
        DataFimVigencia = fim.HasValue ? MetaPeriodo.ParaUtc(new(2026, 11, fim.Value)) : null
    };

    private static RegistroRefeicao Refeicao(int usuario, int dia, params RegistroRefeicaoItem[] itens) =>
        new() { UsuarioId = usuario, DataHoraRegistro = Data(dia, 12), Descricao = "Refeicao", Itens = itens.ToList() };

    private static RegistroRefeicaoItem Item(string nome, decimal? proteinas) =>
        new() { Descricao = nome, Quantidade = 100, Unidade = "g", Proteinas = proteinas };
}
