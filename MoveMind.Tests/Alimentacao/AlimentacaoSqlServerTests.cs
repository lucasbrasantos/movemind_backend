using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.Entities.Registros;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using System.Data.Common;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public sealed class SqlServerFactAttribute : FactAttribute
{
    public SqlServerFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("MOVEMIND_SQL_TESTS") != "true")
            Skip = "Habilite MOVEMIND_SQL_TESTS=true para testar somente movemind_temp1.";
    }
}

[CollectionDefinition("AlimentacaoSqlServer", DisableParallelization = true)]
public class AlimentacaoSqlServerCollection { }

[Collection("AlimentacaoSqlServer")]
public class AlimentacaoSqlServerTests
{
    private static string Connection => Environment.GetEnvironmentVariable("MOVEMIND_SQL_CONNECTION") ?? "Server=(localdb)\\mssqllocaldb;Database=movemind_temp1;Trusted_Connection=True;TrustServerCertificate=True";

    private sealed class ReservaSimultanea : DbCommandInterceptor
    {
        public int Leituras;
        private readonly TaskCompletionSource _duasLeituras = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public override async ValueTask<DbDataReader> ReaderExecutedAsync(DbCommand command, CommandExecutedEventData eventData,
            DbDataReader result, CancellationToken cancellationToken = default)
        {
            if (command.CommandText.Contains("FROM [AnaliseImagemRefeicao]") && command.CommandText.Contains("[Estado] = 2") && command.CommandText.Contains("ORDER BY"))
            {
                if (Interlocked.Increment(ref Leituras) == 2) _duasLeituras.TrySetResult();
                await _duasLeituras.Task.WaitAsync(TimeSpan.FromSeconds(10), cancellationToken);
            }
            return result;
        }
    }

    private sealed class Fixture : IAsyncDisposable
    {
        public int UsuarioId { get; private set; }
        public ApplicationDbContext Context { get; } = new(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).Options);
        public AlimentacaoTests.Storage Fotos { get; } = new();
        public AlimentacaoTests.Identificacao IA { get; } = new();
        public async Task Seed()
        {
            Assert.Equal("movemind_temp1", Context.Database.GetDbConnection().Database);
            Assert.False((await Context.Database.GetPendingMigrationsAsync()).Any());
            var id = Guid.NewGuid().ToString("N");
            var auth = new ApplicationUser { Id = id, UserName = "fixture-sql-" + id, NormalizedUserName = "FIXTURE-SQL-" + id };
            var usuario = new Usuario { AspNetUser = auth, NomeCompleto = "Fixture SQL alimentacao" };
            Context.Usuarios.Add(usuario); await Context.SaveChangesAsync(); UsuarioId = usuario.Id;
        }
        public AnaliseRefeicaoService Analises(ApplicationDbContext context) => new(context, Fotos, IA, new AlimentoService(context),
            Options.Create(new AnaliseRefeicaoOptions()), NullLogger<AnaliseRefeicaoService>.Instance,
            Options.Create(new GeminiOptions { TimeoutSegundos = 60 }), Options.Create(new SupabaseOptions()));
        public RegistroRefeicaoService Refeicoes(ApplicationDbContext context) => new(context, new AlimentoService(context), Fotos);
        public async ValueTask DisposeAsync()
        {
            // Estes objetos pertencem ao storage fake, nunca foram enviados ao bucket real.
            Context.ChangeTracker.Clear();
            var analises = await Context.AnalisesImagemRefeicao.Where(a => a.UsuarioId == UsuarioId && a.Estado != EstadoAnaliseRefeicao.Confirmada).ToArrayAsync();
            foreach (var a in analises) { a.Estado = EstadoAnaliseRefeicao.Cancelada; a.ImagemObjeto = null; a.ImagemDisponivel = false; a.Versao = Guid.NewGuid(); }
            await Context.SaveChangesAsync(); await Context.DisposeAsync();
        }
    }

    [SqlServerFact]
    public async Task CatalogoEmSqlPermiteCompararNomesRepetidosEBuscarDescricao()
    {
        await using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).Options);
        Assert.Equal("movemind_temp1", context.Database.GetDbConnection().Database);
        var catalogo = new AlimentoService(context);
        var arroz = (await catalogo.ListarAsync(new() { Busca = "arroz basmati cozido", TamanhoPagina = 5 })).Data!;
        Assert.NotEmpty(arroz.Itens);
        Assert.All(arroz.Itens, item => { Assert.Contains("basmati", item.Descricao!, StringComparison.OrdinalIgnoreCase); Assert.NotEmpty(item.CodigoTBCA!); });
        var sugestoes = await catalogo.SugerirAsync("arroz", null);
        Assert.Equal(5, sugestoes.Length); Assert.Equal(5, sugestoes.Select(s => s.Descricao).Distinct().Count());
        var detalhe = (await catalogo.ObterAsync(arroz.Itens[0].Id)).Data!;
        Assert.Equal(arroz.Itens[0].CodigoTBCA, detalhe.CodigoTBCA); Assert.NotEmpty(detalhe.Nutrientes);
        var semSal = (await catalogo.ListarAsync(new() { Busca = "feijao branco cozido azeite sem sal", TamanhoPagina = 100 })).Data!;
        Assert.Contains(semSal.Itens, item => item.Id == 2276);
        Assert.DoesNotContain(semSal.Itens, item => item.Id == 2275);
        var comSal = (await catalogo.ListarAsync(new() { Busca = "feijao branco cozido azeite com sal", TamanhoPagina = 100 })).Data!;
        Assert.Contains(comSal.Itens, item => item.Id == 2275);
        Assert.DoesNotContain(comSal.Itens, item => item.Id == 2276);
        Assert.False(context.Database.HasPendingModelChanges());
    }

    [SqlServerFact]
    public async Task DiagnosticoGeminiPersisteNoJsonExistenteSemAlterarSchema()
    {
        await using var f = new Fixture(); await f.Seed();
        Assert.False(f.Context.Database.HasPendingModelChanges());
        var prazo = DateTime.UtcNow.AddMinutes(2);
        var detalhes = new FalhaAnaliseRefeicaoDTO
        {
            Codigo = "GEMINI_INDISPONIVEL", Mensagem = "Serviço indisponível.", AcaoRecomendada = "Aguarde.", Recuperavel = true,
            StatusHttpProvedor = 503, CodigoProvedor = "service_unavailable", Modelo = "gemini-3.5-flash-lite", TentarNovamenteEmUtc = prazo
        };
        var analise = new AnaliseImagemRefeicao
        {
            UsuarioId = f.UsuarioId, IdRequisicao = Guid.NewGuid(), Estado = EstadoAnaliseRefeicao.Falhou,
            CodigoFalha = detalhes.Codigo, FalhaRecuperavel = true, ModeloIA = detalhes.Modelo,
            ExpiraEmUtc = DateTime.UtcNow.AddHours(24), ResultadoJson = JsonSerializer.Serialize(new { Falha = detalhes })
        };
        f.Context.AnalisesImagemRefeicao.Add(analise); await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        var response = (await f.Analises(f.Context).ObterAsync(f.UsuarioId, analise.Id)).Data!;
        Assert.Equal(503, response.Falha!.StatusHttpProvedor); Assert.Equal("service_unavailable", response.Falha.CodigoProvedor);
        Assert.Equal(prazo, response.Falha.TentarNovamenteEmUtc); Assert.Equal("gemini-3.5-flash-lite", response.ModeloIA);
        Assert.False(response.PodeReprocessar); // Sem foto disponivel; este teste nao coloca trabalho na fila.
    }

    [SqlServerFact]
    public async Task DoisProcessadoresLeemOMesmoPendenteMasSoUmExecutaIa()
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = await f.Analises(f.Context).CriarAsync(f.UsuarioId, Guid.NewGuid(), AlimentacaoTests.Png, "image/png"); Assert.True(analise.Success);
        var gate = new ReservaSimultanea();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).AddInterceptors(gate).Options;
        await using var a = new ApplicationDbContext(options); await using var b = new ApplicationDbContext(options);
        await Task.WhenAll(f.Analises(a).ProcessarProximaAsync(), f.Analises(b).ProcessarProximaAsync());
        Assert.Equal(2, gate.Leituras); Assert.Equal(1, f.IA.Chamadas);
        f.Context.ChangeTracker.Clear(); var registro = await f.Context.AnalisesImagemRefeicao.SingleAsync(r => r.Id == analise.Data!.Id);
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, registro.Estado); Assert.Equal(1, registro.Tentativas);
    }

    [SqlServerFact]
    public async Task DoisProcessadoresV2LeemOMesmoPendenteMasSoUmExecutaIa()
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = await f.Analises(f.Context).CriarAsync(f.UsuarioId, Guid.NewGuid(), AlimentacaoTests.Png, "image/png"); Assert.True(analise.Success);
        var gate = new ReservaSimultanea();
        var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).AddInterceptors(gate).Options;
        await using var a = new ApplicationDbContext(options); await using var b = new ApplicationDbContext(options);
        await Task.WhenAll(f.Analises(a).ProcessarProximaAsync2(), f.Analises(b).ProcessarProximaAsync2());
        Assert.Equal(2, gate.Leituras); Assert.Equal(1, f.IA.Chamadas);
        f.Context.ChangeTracker.Clear(); var registro = await f.Context.AnalisesImagemRefeicao.SingleAsync(r => r.Id == analise.Data!.Id);
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, registro.Estado); Assert.Equal(1, registro.Tentativas);
    }

    [SqlServerFact]
    public async Task SaveChangesComNutrienteInvalidoReverteRefeicaoItensEConfirmacao()
    {
        await using var f = new Fixture(); await f.Seed();
        var analise = new AnaliseImagemRefeicao { UsuarioId = f.UsuarioId, Estado = EstadoAnaliseRefeicao.AguardandoConfirmacao, ExpiraEmUtc = DateTime.UtcNow.AddHours(1) };
        f.Context.AnalisesImagemRefeicao.Add(analise); await f.Context.SaveChangesAsync();
        var requestId = Guid.NewGuid();
        var registro = new RegistroRefeicao { UsuarioId = f.UsuarioId, IdRequisicao = requestId, Descricao = "Rollback SQL", DataHoraRegistro = DateTime.Now,
            Itens = [new RegistroRefeicaoItem { Descricao = "Manual", Quantidade = 100, Unidade = "g", Nutrientes = [new() { Codigo = "ENERGIA_KCAL", Nome = "Energia", Unidade = "kcal", Quantidade = -1 }] }] };
        f.Context.RegistrosRefeicao.Add(registro); analise.RegistroRefeicao = registro; analise.Estado = EstadoAnaliseRefeicao.Confirmada; analise.Versao = Guid.NewGuid();
        await Assert.ThrowsAsync<DbUpdateException>(() => f.Context.SaveChangesAsync()); f.Context.ChangeTracker.Clear();
        Assert.False(await f.Context.RegistrosRefeicao.AnyAsync(r => r.IdRequisicao == requestId));
        Assert.Equal(EstadoAnaliseRefeicao.AguardandoConfirmacao, (await f.Context.AnalisesImagemRefeicao.SingleAsync(r => r.Id == analise.Id)).Estado);
        Assert.False(await f.Context.RegistrosRefeicaoItem.AnyAsync(r => r.RegistroRefeicao.UsuarioId == f.UsuarioId));
    }

    [SqlServerFact]
    public async Task ConfirmacaoConcorrenteMesmaChaveTemUmRegistroESnapshotsPrecisos()
    {
        await using var f = new Fixture(); await f.Seed();
        var alimentoId = await f.Context.AlimentosFonte.Where(a => a.CodigoExterno == "BRC0001C" && a.Fonte.Codigo == "TBCA").Select(a => a.AlimentoId).SingleAsync();
        var request = new RegistroRefeicaoRequestDTO { IdRequisicao = Guid.NewGuid(), Descricao = "SQL idempotente", Itens = [new() { AlimentoId = alimentoId, Gramas = 150 }] };
        await using var a = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).Options);
        await using var b = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(Connection).Options);
        var resultados = await Task.WhenAll(f.Refeicoes(a).CriarAsync(f.UsuarioId, request), f.Refeicoes(b).CriarAsync(f.UsuarioId, request));
        Assert.All(resultados, r => Assert.True(r.Success)); Assert.Equal(resultados[0].Data!.Id, resultados[1].Data!.Id);
        Assert.Equal(1, await f.Context.RegistrosRefeicao.CountAsync(r => r.UsuarioId == f.UsuarioId));
        var item = await f.Context.RegistrosRefeicaoItem.Include(i => i.Nutrientes).SingleAsync(i => i.RegistroRefeicao.UsuarioId == f.UsuarioId);
        Assert.Equal(9.315m, item.Gorduras); Assert.Equal(41, item.Nutrientes.Count); Assert.Equal(4, item.Nutrientes.Count(n => n.PossuiTrace && n.Quantidade is null));
        Assert.Null(item.Acucares); Assert.Equal(114, item.Calorias);
    }

    [SqlServerFact]
    public async Task SqlImpedeEstadoInvalidoERequisicaoDuplicadaPorProprietario()
    {
        await using var f = new Fixture(); await f.Seed();
        f.Context.AnalisesImagemRefeicao.Add(new AnaliseImagemRefeicao { UsuarioId = f.UsuarioId, Estado = (EstadoAnaliseRefeicao)99 });
        await Assert.ThrowsAsync<DbUpdateException>(() => f.Context.SaveChangesAsync()); f.Context.ChangeTracker.Clear();
        var id = Guid.NewGuid();
        f.Context.AnalisesImagemRefeicao.Add(new AnaliseImagemRefeicao { UsuarioId = f.UsuarioId, Estado = EstadoAnaliseRefeicao.Falhou, IdRequisicao = id });
        await f.Context.SaveChangesAsync(); f.Context.ChangeTracker.Clear();
        f.Context.AnalisesImagemRefeicao.Add(new AnaliseImagemRefeicao { UsuarioId = f.UsuarioId, Estado = EstadoAnaliseRefeicao.Falhou, IdRequisicao = id });
        var ex = await Assert.ThrowsAsync<DbUpdateException>(() => f.Context.SaveChangesAsync());
        Assert.True(RegistroRefeicaoServiceTestAccess.ConflitoUnico(ex));
    }

    private static class RegistroRefeicaoServiceTestAccess
    {
        public static bool ConflitoUnico(DbUpdateException ex) => ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 };
    }
}
