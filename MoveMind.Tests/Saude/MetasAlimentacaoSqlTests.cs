using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Saude;

public sealed class MetasSqlFactAttribute : FactAttribute
{
    public MetasSqlFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("MOVEMIND_METAS_SQL_TESTS") != "true")
            Skip = "Opt-in: concorrencia SQL exclusiva do movemind_temp1.";
    }
}

[CollectionDefinition("MetasAlimentacaoSql", DisableParallelization = true)]
public class MetasAlimentacaoSqlCollection;

[Collection("MetasAlimentacaoSql")]
public class MetasAlimentacaoSqlTests
{
    [MetasSqlFact]
    public async Task PrioridadesMigrationPermiteAlimentacaoSemPermitirOutrosHabitos()
    {
        await using var db = Context();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        await using var transaction = await db.Database.BeginTransactionAsync();
        var auth = new ApplicationUser { Id = Guid.NewGuid().ToString("N"), UserName = "prioridades-fixture-" + Guid.NewGuid().ToString("N") };
        var user = new Usuario { AspNetUser = auth, NomeCompleto = "Fixture prioridades" };
        db.Usuarios.Add(user); await db.SaveChangesAsync();
        var service = new PrioridadesService(db);
        Assert.True((await service.SalvarAsync(user.Id, new() { Tipos = ["agua", "sono", "alimentacao"] })).Success);
        Assert.Equal(new[] { "agua", "sono", "alimentacao" }, (await service.ObterAsync(user.Id)).Data!.Tipos);
        db.PrioridadesHabito.Add(new() { UsuarioId = user.Id, TipoHabito = MoveMind.Util.Enums.TipoHabito.Medicamento });
        var failure = await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync());
        Assert.IsType<SqlException>(failure.InnerException);
        Assert.Equal(547, ((SqlException)failure.InnerException!).Number);
        await transaction.RollbackAsync();
    }

    private static string Connection
    {
        get
        {
            var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ??
                "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";
            Assert.Equal("movemind_temp1", new SqlConnectionStringBuilder(connection).InitialCatalog);
            return connection;
        }
    }

    private static ApplicationDbContext Context(IInterceptor? interceptor = null)
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection);
        if (interceptor is not null) options.AddInterceptors(interceptor);
        return new(options.Options);
    }

    private sealed class DuasLeituras : DbCommandInterceptor
    {
        private int leituras;
        private readonly TaskCompletionSource ambas = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("FROM [ConfiguracaoMetaAlimentacao]"))
            {
                if (Interlocked.Increment(ref leituras) == 2) ambas.TrySetResult();
                await ambas.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            }
            return result;
        }
    }

    [MetasSqlFact]
    public async Task PrimeirasGravacoesConcorrentesGeramUmSnapshotEUmConflito()
        => await ConcorrenciaAsync(inicial: true);

    [MetasSqlFact]
    public async Task AlteracoesConcorrentesDeTodaALinhaDoTempoGeramUmConflito()
        => await ConcorrenciaAsync(inicial: false);

    private static async Task ConcorrenciaAsync(bool inicial)
    {
        await using var db = Context();
        Assert.Empty(await db.Database.GetPendingMigrationsAsync());
        var auth = new ApplicationUser { Id = Guid.NewGuid().ToString("N"), UserName = "metas-fixture-" + Guid.NewGuid().ToString("N") };
        var usuario = new Usuario { AspNetUser = auth, NomeCompleto = "Fixture concorrencia metas" };
        db.Usuarios.Add(usuario); await db.SaveChangesAsync();
        try
        {
            var versao = 0L;
            if (!inicial)
            {
                var saved = await new MetaAlimentacaoService(db).SalvarAsync(usuario.Id, new()
                { DataInicio = MetaPeriodo.Hoje, Versao = 0, CaloriasKcal = 2000 });
                Assert.True(saved.Success); versao = saved.Data!.Versao;
            }
            var barrier = new DuasLeituras();
            async Task<ServiceResult<MetasAlimentacaoResponseDTO>> Save(decimal calories, bool futura)
            {
                await using var other = Context(barrier);
                return await new MetaAlimentacaoService(other).SalvarAsync(usuario.Id, new()
                { DataInicio = futura ? MetaPeriodo.Hoje.AddDays(2) : MetaPeriodo.Hoje, Versao = versao, CaloriasKcal = calories });
            }
            var results = await Task.WhenAll(Save(2100, false), Save(2200, true));
            Assert.Single(results, e => e.Success);
            Assert.Single(results, e => e.Type == ServiceResultType.Conflict && e.Code == "nutrition_goals_conflict");
            db.ChangeTracker.Clear();
            var config = await db.ConfiguracoesMetaAlimentacao.Include(e => e.Periodos).SingleAsync(e => e.UsuarioId == usuario.Id);
            Assert.Equal(versao + 1, config.Versao);
            Assert.InRange(config.Periodos.Count(e => e.Inicio > MetaPeriodo.Hoje), 0, 1);
            var winner = results.Single(e => e.Success).Data!;
            Assert.Equal(winner.Vigente?.CaloriasKcal,
                config.Periodos.SingleOrDefault(e => e.Inicio <= MetaPeriodo.Hoje && (!e.Fim.HasValue || e.Fim >= MetaPeriodo.Hoje))?.CaloriasKcal);
            var ordenados = config.Periodos.OrderBy(e => e.Inicio).ToArray();
            for (var i = 1; i < ordenados.Length; i++) Assert.True(ordenados[i - 1].Fim < ordenados[i].Inicio);
        }
        finally
        {
            // Limpeza apenas da identidade criada por este teste; cascata inclui seu agregado.
            await db.Users.Where(e => e.Id == auth.Id).ExecuteDeleteAsync();
        }
    }
}
