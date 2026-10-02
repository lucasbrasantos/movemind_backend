using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Metadata;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Entities.Saude;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using Xunit;

namespace MoveMind.Tests.Saude;

public class OnboardingMetasTests
{
    [Fact]
    public void ModeloAtualCorrespondeAoSnapshotDaMigration()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=(localdb)\\MSSQLLocalDB;Database=MoveMindModelCheck;Trusted_Connection=True")
            .Options;
        using var context = new ApplicationDbContext(options);
        var migrations = context.GetService<IMigrationsAssembly>();
        var differ = context.GetService<IMigrationsModelDiffer>();
        var current = context.GetService<IDesignTimeModel>().Model;
        Assert.NotNull(migrations.ModelSnapshot);
        var snapshot = context.GetService<IModelRuntimeInitializer>()
            .Initialize(migrations.ModelSnapshot.Model, designTime: true);
        Assert.False(differ.HasDifferences(
            snapshot.GetRelationalModel(),
            current.GetRelationalModel()));
    }

    private static ApplicationDbContext Context() => new(new DbContextOptionsBuilder<ApplicationDbContext>()
        .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    private static async Task SeedUsers(ApplicationDbContext context)
    {
        context.Usuarios.AddRange(
            new Usuario { Id = 1, AspNetUserId = "user-1", NomeCompleto = "Um" },
            new Usuario { Id = 2, AspNetUserId = "user-2", NomeCompleto = "Dois" });
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task PrioridadesSaoIsoladasPorUsuarioESubstituidas()
    {
        await using var context = Context();
        await SeedUsers(context);
        var service = new PrioridadesService(context);
        Assert.True((await service.SalvarAsync(1, new() { Tipos = ["agua", "sono"] })).Success);
        Assert.True((await service.SalvarAsync(1, new() { Tipos = ["sono"] })).Success);
        Assert.Equal(["sono"], (await service.ObterAsync(1)).Data!.Tipos);
        Assert.Empty((await service.ObterAsync(2)).Data!.Tipos);
        Assert.False((await service.SalvarAsync(1, new() { Tipos = ["rotina"] })).Success);
    }

    [Fact]
    public void SemanaVaiDeDomingoASabadoEAlvoParcialEProporcional()
    {
        var quarta = new DateOnly(2026, 9, 30);
        Assert.Equal((new DateOnly(2026, 9, 27), new DateOnly(2026, 10, 3)), MetaPeriodo.Semana(quarta));
        var meta = new MetaHabito
        {
            TipoHabito = TipoHabito.Agua,
            ValorAlvo = 14,
            Unidade = "litros",
            Periodicidade = PeriodicidadeMeta.Semanal,
            DataInicioVigencia = MetaPeriodo.ParaUtc(quarta),
            DataFimVigencia = MetaPeriodo.ParaUtc(new DateOnly(2026, 10, 1))
        };
        var resumo = MetaPeriodo.Resumir([meta], new DateOnly(2026, 9, 27), new DateOnly(2026, 10, 3), 2000, 4000);
        Assert.Equal(14000m, resumo.Alvo); // 5 dias padrao + 2 dias da meta semanal.
        Assert.True(resumo.MetaConfigurada);
        Assert.True(resumo.MetaPadraoAplicada);
        Assert.Equal("mista", resumo.Periodicidade);
    }

    [Fact]
    public void ConversoesDeAguaESonoEHistoricoPorData()
    {
        var inicio = new DateOnly(2026, 9, 30);
        var antiga = new MetaHabito { TipoHabito = TipoHabito.Sono, ValorAlvo = 8, Unidade = "horas",
            Periodicidade = PeriodicidadeMeta.Diaria, DataInicioVigencia = MetaPeriodo.ParaUtc(inicio),
            DataFimVigencia = MetaPeriodo.ParaUtc(inicio) };
        var nova = new MetaHabito { TipoHabito = TipoHabito.Sono, ValorAlvo = 3360, Unidade = "minutos",
            Periodicidade = PeriodicidadeMeta.Semanal, DataInicioVigencia = MetaPeriodo.ParaUtc(inicio.AddDays(1)) };
        Assert.Same(antiga, MetaPeriodo.Vigente([antiga, nova], inicio));
        Assert.Same(nova, MetaPeriodo.Vigente([antiga, nova], inicio.AddDays(1)));
        Assert.Equal(480m, MetaPeriodo.ValorBase(antiga));
        Assert.Equal(3360m, MetaPeriodo.ValorBase(nova));
        Assert.Equal(480m, MetaPeriodo.AlvoParaDias(nova, 1, 480));
        var agua = new MetaHabito { ValorAlvo = 1500, Unidade = "mililitros" };
        Assert.Equal(1500m, MetaPeriodo.ValorBase(agua));
    }

    [Fact]
    public async Task MetaFuturaPodeSerSubstituidaSemReescreverHistorico()
    {
        await using var context = Context();
        await SeedUsers(context);
        var service = new MetaHabitoService(context);
        var hoje = MetaPeriodo.Hoje;
        var antiga = new MetaHabito { UsuarioId = 1, TipoHabito = TipoHabito.Agua, ValorAlvo = 2,
            Unidade = "litros", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicioVigencia = MetaPeriodo.ParaUtc(hoje.AddDays(-2)), Ativa = true };
        context.MetasHabito.Add(antiga);
        await context.SaveChangesAsync();
        var primeira = await service.SalvarMetaAsync(1, "agua", new MetaHabitoRequestDTO
        {
            ValorAlvo = 3, Unidade = "litros", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicio = hoje.AddDays(2)
        });
        Assert.True(primeira.Success);
        var segunda = await service.SalvarMetaAsync(1, "agua", new MetaHabitoRequestDTO
        {
            ValorAlvo = 4, Unidade = "litros", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicio = hoje.AddDays(3)
        });
        Assert.True(segunda.Success);
        var metas = await context.MetasHabito.Where(x => x.UsuarioId == 1).ToArrayAsync();
        Assert.Equal(2, metas.Length);
        Assert.Equal(2m, MetaPeriodo.Vigente(metas, hoje.AddDays(-1))!.ValorAlvo);
        Assert.Equal(2m, MetaPeriodo.Vigente(metas, hoje)!.ValorAlvo);
        Assert.Equal(4m, MetaPeriodo.Vigente(metas, hoje.AddDays(3))!.ValorAlvo);
        Assert.False((await service.SalvarMetaAsync(1, "agua", new MetaHabitoRequestDTO
        {
            ValorAlvo = 3, Unidade = "horas", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicio = hoje
        })).Success);
        Assert.False((await service.SalvarMetaAsync(1, "agua", new MetaHabitoRequestDTO
        {
            ValorAlvo = 21, Unidade = "litros", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicio = hoje
        })).Success);
        Assert.False((await service.SalvarMetaAsync(1, "agua", new MetaHabitoRequestDTO
        {
            ValorAlvo = 2.123m, Unidade = "litros", Periodicidade = PeriodicidadeMeta.Diaria,
            DataInicio = hoje
        })).Success);
    }

    [Fact]
    public async Task PerfilPreservaPreferenciasEstruturadasEmRequisicaoLegada()
    {
        await using var context = Context();
        await SeedUsers(context);
        var service = new PerfilSaudeService(context);
        Assert.True((await service.SalvarAsync(1, new PerfilSaudeRequestDTO
        {
            PesoKg = 70, Preferencias = "Texto legado", PreferenciasUso = ["ritmo_livre"]
        })).Success);
        Assert.True((await service.SalvarAsync(1, new PerfilSaudeRequestDTO
        {
            PesoKg = 71, Preferencias = "Texto legado"
        })).Success);
        var perfil = (await service.ObterAsync(1)).Data!.Perfil!;
        Assert.Equal(["ritmo_livre"], perfil.PreferenciasUso);
        Assert.Equal("Texto legado", perfil.Preferencias);
        Assert.False((await service.SalvarAsync(1, new PerfilSaudeRequestDTO
        {
            PreferenciasUso = ["valor_desconhecido"]
        })).Success);
    }

    [Fact]
    public async Task ResumoDiarioAguaUsaSemanaEAlvoMistoNaMudancaDeMeta()
    {
        await using var context = Context();
        await SeedUsers(context);
        var quarta = new DateOnly(2026, 9, 30);
        context.MetasHabito.Add(new MetaHabito { UsuarioId = 1, TipoHabito = TipoHabito.Agua,
            ValorAlvo = 14, Unidade = "litros", Periodicidade = PeriodicidadeMeta.Semanal,
            DataInicioVigencia = MetaPeriodo.ParaUtc(quarta) });
        context.RegistrosAgua.Add(new RegistroAgua { UsuarioId = 1,
            DataHoraRegistro = quarta.ToDateTime(new TimeOnly(10, 0)), VolumeMl = 500 });
        await context.SaveChangesAsync();
        var resumo = (await new RegistroAguaService(context).ObterResumoDiarioAsync(1, quarta)).Data!;
        Assert.Equal(500, resumo.TotalConsumidoMl);
        Assert.Equal(14000m, resumo.PeriodoMeta.Alvo);
        Assert.Equal(new DateOnly(2026, 9, 27), resumo.PeriodoMeta.Inicio);
        Assert.Equal(new DateOnly(2026, 10, 3), resumo.PeriodoMeta.Fim);
        Assert.Equal("mista", resumo.PeriodoMeta.Periodicidade);
    }

    [Fact]
    public async Task ResumoSonoSemanalAgrupaPelaDataDeInicio()
    {
        await using var context = Context();
        await SeedUsers(context);
        var quarta = new DateOnly(2026, 9, 30);
        context.MetasHabito.Add(new MetaHabito { UsuarioId = 1, TipoHabito = TipoHabito.Sono,
            ValorAlvo = 56, Unidade = "horas", Periodicidade = PeriodicidadeMeta.Semanal,
            DataInicioVigencia = MetaPeriodo.ParaUtc(quarta) });
        context.RegistrosSono.Add(new RegistroSono { UsuarioId = 1,
            InicioSono = quarta.ToDateTime(new TimeOnly(23, 0)),
            FimSono = quarta.AddDays(1).ToDateTime(new TimeOnly(7, 0)), DuracaoMinutos = 480 });
        await context.SaveChangesAsync();
        var resumo = (await new RegistroSonoService(context).ObterResumoAsync(1, quarta, quarta)).Data!;
        Assert.Equal(480, resumo.TotalMinutos);
        Assert.Null(resumo.MetaDiariaMinutos);
        Assert.Single(resumo.PeriodosMeta);
        Assert.Equal(3360m, resumo.PeriodosMeta[0].Alvo);
        Assert.Equal(480m, resumo.PeriodosMeta[0].Realizado);
    }
}
