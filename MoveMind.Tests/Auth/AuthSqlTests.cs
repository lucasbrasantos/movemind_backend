using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using Xunit;

namespace MoveMind.Tests.Auth;

public sealed class AuthSqlFactAttribute : FactAttribute
{
    public AuthSqlFactAttribute() { if (Environment.GetEnvironmentVariable("MOVEMIND_AUTH_SQL_TESTS") != "true") Skip = "Opt-in: testes exclusivos do movemind_temp1."; }
}

[CollectionDefinition("AuthSql", DisableParallelization = true)]
public class AuthSqlCollection;

[Collection("AuthSql")]
public class AuthSqlTests
{
    private static async Task<AuthFixture> FixtureAsync()
    {
        var connection = Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ?? "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";
        Assert.Equal("movemind_temp1", new SqlConnectionStringBuilder(connection).InitialCatalog);
        var f = await AuthFixture.CriarAsync(connection);
        Assert.Empty(await f.Db.Database.GetPendingMigrationsAsync());
        return f;
    }

    [AuthSqlFact]
    public async Task MesmoCodigoConsumidoEmParaleloEmiteUmaUnicaSessao()
    {
        await using var f = await FixtureAsync();
        var challenge = await f.CadastrarAsync();
        var code = f.Mail.Codigo;
        async Task<bool> Confirmar()
        {
            await using var scope = f.Provider.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<AuthService>().ConfirmarEmailAsync(new() { DesafioId = challenge.DesafioId, Codigo = code });
            return result.Success;
        }
        var results = await Task.WhenAll(Confirmar(), Confirmar());
        Assert.Single(results, x => x);
        Assert.Single(results, x => !x);
    }

    [AuthSqlFact]
    public async Task ReenviosParalelosRespeitamIntervaloETimestampUtc()
    {
        await using var f = await FixtureAsync();
        var challenge = await f.CadastrarAsync();
        f.Clock.Advance(TimeSpan.FromSeconds(61));
        async Task<bool> Reenviar()
        {
            await using var scope = f.Provider.CreateAsyncScope();
            var result = await scope.ServiceProvider.GetRequiredService<AuthService>().ReenviarAsync(challenge.DesafioId);
            var dto = Assert.IsType<DesafioAuthDTO>(result.Data);
            Assert.Equal(DateTimeKind.Utc, dto.ExpiraEm.Kind);
            Assert.Equal(DateTimeKind.Utc, dto.ReenviarEm.Kind);
            return result.Success;
        }
        var results = await Task.WhenAll(Reenviar(), Reenviar());
        Assert.Single(results, x => x);
        Assert.Equal(2, f.Mail.Envios);
    }

    [AuthSqlFact]
    public async Task TentativasConcorrentesNaoSePerdemENaoUltrapassamCinco()
    {
        await using var f = await FixtureAsync();
        var challenge = await f.CadastrarAsync();
        var code = f.Mail.Codigo;
        async Task Errar()
        {
            await using var scope = f.Provider.CreateAsyncScope();
            Assert.False((await scope.ServiceProvider.GetRequiredService<AuthService>().ConfirmarEmailAsync(new() { DesafioId = challenge.DesafioId, Codigo = "errado" })).Success);
        }
        await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Errar()));
        f.Db.ChangeTracker.Clear();
        Assert.Equal(5, (await f.Db.DesafiosAutenticacao.SingleAsync(x => x.Id == challenge.DesafioId)).Tentativas);
        Assert.False((await f.Auth.ConfirmarEmailAsync(new() { DesafioId = challenge.DesafioId, Codigo = code })).Success);
    }
}
