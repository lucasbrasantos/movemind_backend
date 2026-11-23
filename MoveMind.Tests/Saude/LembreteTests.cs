using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Saude;

public sealed class AgendaLembretesSqlFactAttribute : FactAttribute
{
    public AgendaLembretesSqlFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("MOVEMIND_SQL_TESTS") != "true")
            Skip = "Opt-in: SQL Server no movemind_temp1.";
    }
}

public sealed class LembreteTests
{
    private static DateTimeOffset SegundaAsOito => new(2026, 11, 23, 11, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task PausaPreservaPreferenciasERetomaComOsProximosHorarios()
    {
        await using var db = await ContextoEmMemoria();
        var clock = new Relogio { Agora = SegundaAsOito };
        var service = new LembreteService(db, clock);
        var chave = Guid.NewGuid();
        var novo = new SalvarLembreteDTO("personalizado", "Levar as chaves", "Mesa", ["16:30", "09:00"], [1, 5], null, chave);
        Assert.True((await service.SalvarAsync(1, null, novo, default)).Success);
        Assert.True((await service.SalvarAsync(1, null, novo, default)).Success);
        var principal = Assert.Single((await service.ListarAsync(1, default)).Data!.Lembretes);
        Assert.Equal(new[] { "09:00", "16:30" }, principal.Horarios);
        Assert.Equal(new DateTime(2026, 11, 23, 9, 0, 0), principal.ProximoEnvioEmBrasilia);
        Assert.True((await service.SalvarAsync(1, null, novo with { Tipo = "sono", ChaveCadastro = null }, default)).Success);
        var segundo = (await service.ListarAsync(1, default)).Data!.Lembretes.Single(l => l.Id != principal.Id);
        Assert.True((await service.AlterarEstadoAsync(1, segundo.Id, false, default)).Success);

        Assert.Equal(ServiceResultType.NotFound, (await service.ExcluirAsync(2, principal.Id, default)).Type);
        Assert.True((await service.PausarAgendaAsync(1, true, default)).Success);
        var pausada = (await service.ListarAsync(1, default)).Data!;
        Assert.True(pausada.Pausados);
        Assert.Null(pausada.Lembretes[0].ProximoEnvioEmBrasilia);
        Assert.True(pausada.Lembretes.Single(l => l.Id == principal.Id).Ativo);
        clock.Agora = SegundaAsOito.AddHours(4);
        Assert.True((await service.PausarAgendaAsync(1, false, default)).Success);
        var retomada = (await service.ListarAsync(1, default)).Data!;
        Assert.False(retomada.Pausados);
        Assert.Equal(new DateTime(2026, 11, 23, 16, 30, 0), retomada.Lembretes[0].ProximoEnvioEmBrasilia);
        Assert.False(retomada.Lembretes.Single(l => l.Id == segundo.Id).Ativo);
    }

    [Fact]
    public async Task FrequenciaValidaDiasEProximoHorarioNaViradaDaSemana()
    {
        await using var db = await ContextoEmMemoria();
        var clock = new Relogio { Agora = SegundaAsOito.AddHours(16) };
        var service = new LembreteService(db, clock);
        var novo = new SalvarLembreteDTO("agua", "Beber água", null, ["08:00"], [1], null);
        Assert.True((await service.SalvarAsync(1, null, novo, default)).Success);
        var item = Assert.Single((await service.ListarAsync(1, default)).Data!.Lembretes);
        Assert.Equal(new DateTime(2026, 11, 30, 8, 0, 0), item.ProximoEnvioEmBrasilia);
        Assert.Equal(ServiceResultType.ValidationError, (await service.SalvarAsync(1, null,
            novo with { DiasSemana = [], DataUnica = new DateOnly(2026, 11, 23) }, default)).Type);
        Assert.Equal(ServiceResultType.ValidationError, (await service.SalvarAsync(1, null,
            novo with { Horarios = ["08:00", "08:00"] }, default)).Type);
    }

    [Fact]
    public async Task MedicamentoTemAgendaPrivadaEObedeceAPausaDaConta()
    {
        await using var db = await ContextoEmMemoria();
        var clock = new Relogio { Agora = SegundaAsOito };
        var medicamentos = new MedicamentoService(db, clock);
        var agenda = new LembreteService(db, clock);
        Assert.True((await medicamentos.SalvarAsync(1, null, new("Exemplo", "Dose cadastrada", "09:00"), default)).Success);
        var item = Assert.Single((await medicamentos.ListarAsync(1, default)).Data!.Itens);
        Assert.Equal(new DateTime(2026, 11, 23, 9, 0, 0), item.Proximo);
        Assert.Empty((await medicamentos.ListarAsync(2, default)).Data!.Itens);
        Assert.Empty((await agenda.ListarAsync(1, default)).Data!.Lembretes);
        Assert.Equal("Lembrete de medicamento", Assert.Single(db.Lembretes).Titulo);

        await agenda.PausarAgendaAsync(1, true, default);
        Assert.Null(Assert.Single((await medicamentos.ListarAsync(1, default)).Data!.Itens).Proximo);
        await agenda.PausarAgendaAsync(1, false, default);
        Assert.NotNull(Assert.Single((await medicamentos.ListarAsync(1, default)).Data!.Itens).Proximo);

        await medicamentos.ArquivarAsync(1, item.Id, default);
        Assert.Empty((await medicamentos.ListarAsync(1, default)).Data!.Itens);
        Assert.False(Assert.Single((await medicamentos.ListarAsync(1, default, incluirArquivados: true)).Data!.Itens).Ativo);
        Assert.False(Assert.Single(db.Lembretes).Ativo);
    }

    [Fact]
    public async Task RotinaMultihorarioPreservaDosesEDiasComAvisosOpcionais()
    {
        await using var db = await ContextoEmMemoria();
        var service = new MedicamentoService(db, new Relogio { Agora = SegundaAsOito });
        var cadastro = new SalvarMedicamentoDTO("Exemplo", "Dose padrão",
            Descricao: "Descrição", Horarios: [new("18:00", "Dose da noite"), new("09:00", null)],
            DiasSemana: [1, 3], LembretesAtivos: false);
        Assert.True((await service.SalvarAsync(1, null, cadastro, default)).Success);
        Assert.Empty(db.Lembretes);
        var item = Assert.Single((await service.ListarAsync(1, default)).Data!.Itens);
        Assert.Equal("Dose da noite", item.Horarios[1].Dose);
        Assert.Equal(new DateTime(2026, 11, 23, 9, 0, 0), item.ProximoHorario);
        Assert.Null(item.Proximo);
        Assert.NotNull(item.CriadoEm);
        Assert.True((await service.SalvarAsync(1, item.Id, cadastro with { LembretesAtivos = true }, default)).Success);
        var lembrete = Assert.Single(db.Lembretes);
        Assert.Equal("18:00", lembrete.HorariosAdicionais);
        Assert.Equal("1,3", lembrete.DiasSemana);
        Assert.True((await service.SalvarAsync(1, item.Id, cadastro, default)).Success);
        Assert.False(lembrete.Ativo);
        Assert.Equal(2, Assert.Single((await service.ListarAsync(1, default)).Data!.Itens).Horarios.Length);
    }

    [AgendaLembretesSqlFact]
    public async Task AgendamentoUnicoDisparaUmaVezEGravaNaCentral()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ??
            "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";
        Assert.Equal("movemind_temp1", new SqlConnectionStringBuilder(connection).InitialCatalog);
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection).Options);
        await using var transaction = await db.Database.BeginTransactionAsync();
        var usuario = new Usuario
        {
            NomeCompleto = "Fixture lembretes",
            AspNetUser = new ApplicationUser { UserName = "lembrete-" + Guid.NewGuid().ToString("N") }
        };
        db.Usuarios.Add(usuario);
        await db.SaveChangesAsync();
        var clock = new Relogio { Agora = SegundaAsOito };
        var envio = new EnvioFake();
        var push = new PushService(db, envio, clock);
        var agenda = new LembreteService(db, clock);
        Assert.True((await push.RegistrarAsync(usuario.Id, new(Guid.NewGuid(), "c" + Guid.NewGuid().ToString("N")), default)).Success);
        Assert.True((await agenda.SalvarAsync(usuario.Id, null, new(
            "personalizado", "Levar as chaves", "Mesa", ["09:00"], [], new DateOnly(2026, 11, 23)), default)).Success);
        var medicamentos = new MedicamentoService(db, clock);
        Assert.True((await medicamentos.SalvarAsync(usuario.Id, null, new("Exemplo", "Dose registrada", "09:00"), default)).Success);
        Assert.NotNull(Assert.Single((await medicamentos.ListarAsync(usuario.Id, default)).Data!.Itens).Proximo);

        clock.Agora = SegundaAsOito.AddHours(1);
        var worker = new LembreteDisparador(db, push, clock);
        await worker.ProcessarAsync(default);
        await worker.ProcessarAsync(default);

        Assert.Equal(2, envio.Avisos.Count(a => a.UsuarioId == usuario.Id));
        var aviso = Assert.Single(envio.Avisos, a => a.UsuarioId == usuario.Id && a.Aviso.Tipo == "custom_reminder").Aviso;
        var avisoMedicamento = Assert.Single(envio.Avisos,
            a => a.UsuarioId == usuario.Id && a.Aviso.Tipo == "medication_reminder").Aviso;
        Assert.Equal("custom_reminder", aviso.Tipo);
        Assert.Equal("Levar as chaves", aviso.Titulo);
        Assert.Equal("Lembrete de medicamento", avisoMedicamento.Titulo);
        Assert.DoesNotContain("Dose registrada", avisoMedicamento.Mensagem);
        Assert.Contains((await push.ListarAsync(usuario.Id, null, default)).Data!.Itens, n => n.Id == aviso.Id);
        Assert.False(Assert.Single((await agenda.ListarAsync(usuario.Id, default)).Data!.Lembretes).Ativo);
        await transaction.RollbackAsync();
    }

    private static async Task<ApplicationDbContext> ContextoEmMemoria()
    {
        var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        db.Usuarios.AddRange(new Usuario { Id = 1, AspNetUserId = "um" }, new Usuario { Id = 2, AspNetUserId = "dois" });
        await db.SaveChangesAsync();
        return db;
    }

    private sealed class Relogio : TimeProvider
    {
        public DateTimeOffset Agora { get; set; }
        public override DateTimeOffset GetUtcNow() => Agora;
    }

    private sealed class EnvioFake : IEnvioPush
    {
        public List<(int UsuarioId, NotificacaoPushDTO Aviso)> Avisos { get; } = [];

        public Task<StatusEnvioPush> EnviarAsync(string fid, int usuarioId, NotificacaoPushDTO aviso, CancellationToken ct)
        {
            Avisos.Add((usuarioId, aviso));
            return Task.FromResult(StatusEnvioPush.Aceito);
        }
    }
}
