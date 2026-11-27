using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Registros;

public class RegistrosTests
{
    private static async Task<ApplicationDbContext> Context()
    {
        var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        context.Usuarios.AddRange(
            new Usuario { Id = 1, AspNetUserId = "registros-1", NomeCompleto = "Um", Ativo = true },
            new Usuario { Id = 2, AspNetUserId = "registros-2", NomeCompleto = "Dois", Ativo = true });
        await context.SaveChangesAsync();
        return context;
    }

    private static DateOnly Ontem => DateOnly.FromDateTime(HorarioBrasilia.Agora()).AddDays(-1);
    private static RegistroAguaRequestDTO Agua(DateOnly dia, int volume = 250) => new()
    { VolumeMl = volume, DataHoraRegistro = dia.ToDateTime(new TimeOnly(12, 0)) };

    [Fact]
    public async Task AguaAtualizaMesmoIdPreservaDataOrigemEOIsolamento()
    {
        await using var context = await Context();
        var service = new RegistroAguaService(context);
        var request = Agua(Ontem);
        request.OrigemRegistro = OrigemRegistro.Integracao;
        request.Observacoes = "  original  ";
        var original = (await service.CriarAsync(1, request)).Data!;
        var other = await service.AtualizarAsync(2, original.Id, Agua(Ontem, 500));
        Assert.Equal(ServiceResultType.NotFound, other.Type);
        Assert.Equal(ServiceResultType.NotFound, (await service.ExcluirAsync(2, original.Id)).Type);
        Assert.Equal(ServiceResultType.NotFound, (await service.AtualizarAsync(1, int.MaxValue, request)).Type);

        var updated = await service.AtualizarAsync(1, original.Id, new()
        { VolumeMl = 350, Observacoes = "original" });
        Assert.True(updated.Success);
        Assert.Equal(original.Id, updated.Data!.Id);
        Assert.Equal(original.DataHoraRegistro, updated.Data.DataHoraRegistro);
        Assert.Equal(OrigemRegistro.Integracao, updated.Data.OrigemRegistro);
        Assert.Equal("original", updated.Data.Observacoes);
        Assert.Single(context.RegistrosAgua);
    }

    [Fact]
    public async Task AguaIntervaloIncluiLimitesContaAntesDePaginarEDesempataPorId()
    {
        await using var context = await Context();
        var service = new RegistroAguaService(context);
        var dia = Ontem.AddDays(-3);
        await service.CriarAsync(1, Agua(dia.AddDays(-1)));
        var first = (await service.CriarAsync(1, Agua(dia))).Data!;
        var second = (await service.CriarAsync(1, Agua(dia))).Data!;
        await service.CriarAsync(1, new() { VolumeMl = 350, DataHoraRegistro = dia.AddDays(2).ToDateTime(new TimeOnly(23, 59, 59)) });
        await service.CriarAsync(1, Agua(dia.AddDays(3)));
        await service.CriarAsync(2, Agua(dia));
        var page = (await service.ListarAsync(1, new()
        { Inicio = dia, Fim = dia.AddDays(2), Pagina = 2, TamanhoPagina = 1 })).Data!;
        Assert.Equal(3, page.TotalItens);
        Assert.Equal(3, page.TotalPaginas);
        Assert.Equal(second.Id, Assert.Single(page.Itens).Id);
        var last = (await service.ListarAsync(1, new()
        { Inicio = dia, Fim = dia.AddDays(2), Pagina = 3, TamanhoPagina = 1 })).Data!;
        Assert.Equal(first.Id, Assert.Single(last.Itens).Id);
        Assert.Equal(2, (await service.ListarAsync(1, new() { Data = dia })).Data!.TotalItens);
        Assert.Equal(0, (await service.ListarAsync(1, new())).Data!.TotalItens);
    }

    [Theory]
    [InlineData(true, false, false)]
    [InlineData(false, true, false)]
    [InlineData(true, true, true)]
    public async Task AguaRejeitaIntervalosIncompletosOuMisturados(bool inicio, bool fim, bool data)
    {
        await using var context = await Context();
        var response = await new RegistroAguaService(context).ListarAsync(1, new()
        { Inicio = inicio ? Ontem : null, Fim = fim ? Ontem : null, Data = data ? Ontem : null });
        Assert.Equal(ServiceResultType.ValidationError, response.Type);
    }

    [Fact]
    public async Task AguaRejeitaIntervaloInvertidoEValidacoesNaoAlteramRegistro()
    {
        await using var context = await Context();
        var service = new RegistroAguaService(context);
        Assert.False((await service.ListarAsync(1, new() { Inicio = Ontem, Fim = Ontem.AddDays(-1) })).Success);
        var original = (await service.CriarAsync(1, Agua(Ontem))).Data!;
        RegistroAguaRequestDTO[] invalidos = [
            Agua(Ontem, 0), Agua(Ontem, -1),
            new() { VolumeMl = 250, DataHoraRegistro = HorarioBrasilia.Agora().AddMinutes(6) },
            new() { VolumeMl = 250, Observacoes = new string('x', 513) },
            new() { VolumeMl = 250, OrigemRegistro = (OrigemRegistro)99 }
        ];
        foreach (var request in invalidos)
        {
            Assert.False((await service.CriarAsync(1, request)).Success);
            Assert.False((await service.AtualizarAsync(1, original.Id, request)).Success);
        }
        Assert.Equal(250, context.RegistrosAgua.Single().VolumeMl);
        var agora = (await service.CriarAsync(1, new() { VolumeMl = 200 })).Data!;
        Assert.InRange((HorarioBrasilia.Agora() - agora.DataHoraRegistro).TotalSeconds, 0, 10);
        Assert.True((await service.CriarAsync(1, new() { VolumeMl = 1, DataHoraRegistro = HorarioBrasilia.Agora().AddMinutes(4) })).Success);
    }

    [Fact]
    public async Task AguaMudancaDeSemanaEExclusaoAtualizamResumoReal()
    {
        await using var context = await Context();
        var service = new RegistroAguaService(context);
        var semana = MetaPeriodo.Semana(Ontem.AddDays(-7));
        context.MetasHabito.Add(new MetaHabito
        {
            UsuarioId = 1, TipoHabito = TipoHabito.Agua, ValorAlvo = 14, Unidade = "litros",
            Periodicidade = PeriodicidadeMeta.Semanal, DataInicioVigencia = MetaPeriodo.ParaUtc(semana.Inicio),
            DataFimVigencia = MetaPeriodo.ParaUtc(semana.Fim)
        });
        await context.SaveChangesAsync();
        var created = (await service.CriarAsync(1, Agua(semana.Inicio, 500))).Data!;
        Assert.Equal(500, (await service.ObterResumoDiarioAsync(1, semana.Fim)).Data!.PeriodoMeta.Realizado);
        var novoDia = semana.Fim.AddDays(1);
        await service.AtualizarAsync(1, created.Id, Agua(novoDia, 750));
        Assert.Equal(0, (await service.ObterResumoDiarioAsync(1, semana.Fim)).Data!.PeriodoMeta.Realizado);
        Assert.Equal(750, (await service.ObterResumoDiarioAsync(1, novoDia)).Data!.TotalConsumidoMl);
        Assert.True((await service.ExcluirAsync(1, created.Id)).Success);
        Assert.Equal(0, (await service.ObterResumoDiarioAsync(1, novoDia)).Data!.TotalConsumidoMl);
    }

    [Fact]
    public async Task SonoEditaSemFalsaSobreposicaoAceitaAdjacenciaEFiltraInicio()
    {
        await using var context = await Context();
        var service = new RegistroSonoService(context);
        var dia = Ontem.AddDays(-2);
        var inicio = dia.ToDateTime(new TimeOnly(23, 0));
        var fim = dia.AddDays(1).ToDateTime(new TimeOnly(6, 0));
        var created = (await service.CriarAsync(1, new() { InicioSono = inicio, FimSono = fim })).Data!;
        var updated = await service.AtualizarAsync(1, created.Id, new()
        { InicioSono = inicio, FimSono = fim, QualidadeSono = 5, Observacoes = "descanso" });
        Assert.True(updated.Success);
        Assert.Equal(420, updated.Data!.DuracaoMinutos);
        Assert.Equal(5, updated.Data.QualidadeSono);
        Assert.Equal(1, (await service.ListarAsync(1, new() { Inicio = dia, Fim = dia })).Data!.TotalItens);
        Assert.Equal(0, (await service.ListarAsync(1, new() { Inicio = dia.AddDays(1), Fim = dia.AddDays(1) })).Data!.TotalItens);
        var adjacent = await service.CriarAsync(1, new() { InicioSono = fim, FimSono = fim.AddHours(1) });
        Assert.True(adjacent.Success);
        Assert.Equal(ServiceResultType.Conflict, (await service.AtualizarAsync(1, created.Id,
            new() { InicioSono = inicio, FimSono = fim.AddMinutes(1) })).Type);
        Assert.Equal(ServiceResultType.NotFound, (await service.AtualizarAsync(2, created.Id,
            new() { InicioSono = inicio, FimSono = fim })).Type);
        Assert.Equal(ServiceResultType.NotFound, (await service.ExcluirAsync(2, created.Id)).Type);
        Assert.Equal(480, (await service.ObterResumoAsync(1, dia, dia.AddDays(1))).Data!.TotalMinutos);
        await service.AtualizarAsync(1, created.Id, new() { InicioSono = inicio.AddDays(-7), FimSono = fim.AddDays(-7) });
        Assert.Equal(60, (await service.ObterResumoAsync(1, dia, dia.AddDays(1))).Data!.TotalMinutos);
        await service.ExcluirAsync(1, adjacent.Data!.Id);
        Assert.Equal(0, (await service.ObterResumoAsync(1, dia, dia.AddDays(1))).Data!.TotalMinutos);
    }

    [Fact]
    public async Task SonoValidaPeriodoQualidadeObservacoesEFuturo()
    {
        await using var context = await Context();
        var service = new RegistroSonoService(context);
        var inicio = Ontem.ToDateTime(new TimeOnly(10, 0));
        RegistroSonoRequestDTO[] invalidos = [
            new() { InicioSono = inicio, FimSono = inicio },
            new() { InicioSono = inicio, FimSono = inicio.AddMinutes(-1) },
            new() { InicioSono = inicio, FimSono = inicio.AddHours(1), QualidadeSono = 0 },
            new() { InicioSono = inicio, FimSono = inicio.AddHours(1), QualidadeSono = 6 },
            new() { InicioSono = inicio, FimSono = inicio.AddHours(1), Observacoes = new string('x', 513) },
            new() { InicioSono = HorarioBrasilia.Agora(), FimSono = HorarioBrasilia.Agora().AddMinutes(6) }
        ];
        foreach (var request in invalidos) Assert.False((await service.CriarAsync(1, request)).Success);
        Assert.Empty(context.RegistrosSono);
    }

    [Theory]
    [InlineData(PeriodicidadeMeta.Diaria, 510)]
    [InlineData(PeriodicidadeMeta.Semanal, 570)]
    public async Task SonoPorFimSomaNoDiaDoDespertarEUsaOMesmoCriterioNaMeta(
        PeriodicidadeMeta periodicidade, int realizado)
    {
        await using var context = await Context();
        var service = new RegistroSonoService(context);
        var despertar = MetaPeriodo.Semana(Ontem.AddDays(-7)).Inicio;
        var meiaNoite = despertar.ToDateTime(TimeOnly.MinValue);
        context.MetasHabito.Add(new MetaHabito
        {
            UsuarioId = 1, TipoHabito = TipoHabito.Sono, Unidade = "horas",
            ValorAlvo = periodicidade == PeriodicidadeMeta.Semanal ? 56 : 8,
            Periodicidade = periodicidade, DataInicioVigencia = MetaPeriodo.ParaUtc(despertar)
        });
        await context.SaveChangesAsync();

        var noite = (await service.CriarAsync(1, new()
        { InicioSono = meiaNoite.AddMinutes(-30), FimSono = meiaNoite.AddMinutes(450) })).Data!;
        var cochilo = (await service.CriarAsync(1, new()
        { InicioSono = meiaNoite.AddHours(13), FimSono = meiaNoite.AddMinutes(810) })).Data!;
        await service.CriarAsync(1, new()
        { InicioSono = meiaNoite.AddHours(23), FimSono = meiaNoite.AddDays(1) });
        await service.CriarAsync(2, new()
        { InicioSono = meiaNoite.AddHours(10), FimSono = meiaNoite.AddHours(11) });

        var resumo = (await service.ObterResumoAsync(1, despertar, despertar, porFimSono: true)).Data!;
        Assert.Equal(510, resumo.TotalMinutos);
        Assert.Equal(510m, resumo.MediaMinutos);
        Assert.Equal(2, resumo.QuantidadeRegistros);
        Assert.Equal((decimal)realizado, Assert.Single(resumo.PeriodosMeta).Realizado);

        var lista = (await service.ListarAsync(1, new()
        { Inicio = despertar, Fim = despertar, PorFimSono = true, OrdenarPor = "fimSono" })).Data!;
        Assert.Equal(new[] { cochilo.Id, noite.Id }, lista.Itens.Select(item => item.Id));
        Assert.Equal(90, (await service.ObterResumoAsync(1, despertar, despertar)).Data!.TotalMinutos);
        Assert.Equal(480, (await service.ObterResumoAsync(1, despertar.AddDays(-1), despertar.AddDays(-1))).Data!.TotalMinutos);
    }
}
