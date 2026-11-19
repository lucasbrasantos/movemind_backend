using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.DAO.Data;
using MoveMind.DAO.Entities.Identity;
using MoveMind.DAO.IService;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using MoveMind.Util.Enums;
using MoveMind.Util.Helpers;
using System.Diagnostics;
using System.Text.Json;

var mode = args.FirstOrDefault() ?? "measure";
var connection = Environment.GetEnvironmentVariable("BENCH_CONNECTION") ?? throw new InvalidOperationException("BENCH_CONNECTION ausente.");
var cs = new SqlConnectionStringBuilder(connection);
var tempIndexOnly = mode is "index-temp1" or "live-worker" or "replay-catalog";
if (tempIndexOnly ? cs.InitialCatalog != "movemind_temp1" :
    cs.InitialCatalog is not ("movemind_bench_v2" or "movemind_bench_v21") || !cs.DataSource.Equals("(localdb)\\MoveMindBench21", StringComparison.OrdinalIgnoreCase))
    throw new InvalidOperationException("Operacao restrita ao ambiente isolado de benchmark (ou index-temp1).");
var output = Path.GetFullPath(Environment.GetEnvironmentVariable("BENCH_OUTPUT") ?? "results"); Directory.CreateDirectory(output);
var dataset = Environment.GetEnvironmentVariable("BENCH_DATASET") ?? throw new InvalidOperationException("BENCH_DATASET ausente.");
var version =
#if V21
    "2.1";
#else
    "2.0";
#endif
ApplicationDbContext Context(Measurement? m = null) => new(new DbContextOptionsBuilder<ApplicationDbContext>()
    .UseSqlServer(connection, o => o.CommandTimeout(180)).AddInterceptors(new Probe(m)).Options);
if (mode == "replay-catalog")
{
#if V21
    await CatalogReplay.RunAsync(connection, output);
#endif
    return;
}
if (mode == "live-worker")
{
#if V21
    await Live.RunWorkerAsync(connection, output, version);
#endif
    return;
}
if (tempIndexOnly)
{
#if V21
    await using var ctx = Context();
    await new AlimentoIndiceBuscaService(ctx, NullLogger<AlimentoIndiceBuscaService>.Instance).InicializarAsync();
#endif
    return;
}
if (mode is "init" or "grow")
{
    await using var ctx = Context();
    if (mode == "init")
    {
        await ctx.Database.MigrateAsync();
        await ctx.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET QUERY_STORE=ON (OPERATION_MODE=READ_WRITE, QUERY_CAPTURE_MODE=ALL, MAX_STORAGE_SIZE_MB=256)");
        await new NutricaoImportacaoService(ctx, NullLogger<NutricaoImportacaoService>.Instance).ImportarAsync(new() { Caminho = dataset }, 100);
    }
    else
    {
        await ctx.Database.OpenConnectionAsync();
        await using var cmd = ctx.Database.GetDbConnection().CreateCommand(); cmd.CommandTimeout = 180;
        cmd.CommandText = await File.ReadAllTextAsync(Path.Combine(AppContext.BaseDirectory, "grow.sql"));
        await cmd.ExecuteNonQueryAsync(); await ctx.Database.CloseConnectionAsync();
    }
    var sw = Stopwatch.StartNew(); var before = GC.GetTotalAllocatedBytes(true);
#if V21
    await new AlimentoIndiceBuscaService(ctx, NullLogger<AlimentoIndiceBuscaService>.Instance).InicializarAsync();
#endif
    var indexMs = sw.Elapsed.TotalMilliseconds;
    if (!await ctx.Usuarios.AnyAsync(u => u.AspNetUserId == "benchmark-public-fixture"))
    {
        ctx.Usuarios.Add(new Usuario { NomeCompleto = "Benchmark publico", AspNetUser = new ApplicationUser
            { Id = "benchmark-public-fixture", UserName = "benchmark-public-fixture", NormalizedUserName = "BENCHMARK-PUBLIC-FIXTURE" } });
        await ctx.SaveChangesAsync();
    }
    var user = await ctx.Usuarios.Where(u => u.AspNetUserId == "benchmark-public-fixture").Select(u => u.Id).SingleAsync();
    var foodIds = await ctx.Alimentos.OrderBy(a => a.Id).Select(a => a.Id).Take(30).ToArrayAsync();
    if (!await ctx.RegistrosRefeicao.AnyAsync(r => r.UsuarioId == user))
        for (var i = 0; i < 50; i++)
        {
            var response = await new RegistroRefeicaoService(ctx, new AlimentoService(ctx), new Storage()).CriarAsync(user,
                new RegistroRefeicaoRequestDTO { IdRequisicao = Guid.NewGuid(), DataHoraRegistro = new DateTime(2026, 10, 1, 12, i % 60, 0),
                    Descricao = "Refeicao sintetica publica", Itens = foodIds.Take(6).Select(id => new RefeicaoItemRequestDTO { AlimentoId = id, Gramas = 100 }).ToArray() });
            if (!response.Success) throw new InvalidOperationException("Fixture de refeicao recusada: " + response.Message);
            ctx.ChangeTracker.Clear();
        }
    var size = await ctx.Database.SqlQueryRaw<TableSize>("SELECT OBJECT_NAME(p.object_id) Tabela, SUM(p.used_page_count)*8 Kilobytes FROM sys.dm_db_partition_stats p GROUP BY p.object_id").ToArrayAsync();
    var setupPath = Path.Combine(output, $"setup-{version}-{await ctx.Alimentos.CountAsync()}.json");
    if (File.Exists(setupPath)) setupPath = setupPath.Replace(".json", "-recheck-" + DateTime.UtcNow.ToString("yyyyMMddHHmmss") + ".json");
    await File.WriteAllTextAsync(setupPath, JsonSerializer.Serialize(new
        { version, indexMs, allocatedBytes = GC.GetTotalAllocatedBytes(true) - before, tables = size }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine($"Setup {version}: {await ctx.Alimentos.CountAsync()} alimentos; indice {indexMs:F1} ms"); return;
}
if (mode == "live")
{
    await Live.RunAsync(connection, output, version);
    return;
}

await using var setup = Context();
await setup.Database.ExecuteSqlRawAsync("ALTER DATABASE CURRENT SET QUERY_STORE CLEAR ALL");
var count = await setup.Alimentos.CountAsync();
var usuarioId = await setup.Usuarios.Where(u => u.AspNetUserId == "benchmark-public-fixture").Select(u => u.Id).SingleAsync();
var ids = await setup.Alimentos.OrderBy(a => a.Id).Select(a => a.Id).Take(30).ToArrayAsync();
var refeicaoId = await setup.RegistrosRefeicao.Where(r => r.UsuarioId == usuarioId).Select(r => r.Id).FirstAsync();
if (mode == "stats")
{
    var m = new Measurement(); await using var c = Context(m); await c.Database.OpenConnectionAsync();
    var conn = (SqlConnection)c.Database.GetDbConnection(); conn.InfoMessage += (_, e) => m.AddStatistics(e.Message);
    using (var cmd = conn.CreateCommand()) { cmd.CommandText = "SET LANGUAGE us_english; SET STATISTICS IO ON; SET STATISTICS TIME ON;"; await cmd.ExecuteNonQueryAsync(); }
    await new AlimentoService(c).ObterAsync(ids[0]);
    Console.WriteLine(JsonSerializer.Serialize(m)); return;
}
if (mode == "functional")
{
    await Functional.RunAsync(connection, output, version, count, usuarioId);
    return;
}
var inputs = new[] { ("Arroz", "Cozido"), ("Feijao", "Cozido"), ("Frango", "Grelhado"), ("Tomate", "Cru"), ("Ovo", "Cozido"), ("Mandioca", "Cozida") };
var scenarios = new Dictionary<string, Func<ApplicationDbContext, Task<object?>>>
{
    ["sugestoes-1"] = async c => await new AlimentoService(c).SugerirEmLoteAsync2([new() { Nome = "Arroz", Preparo = "Cozido" }], 15),
    ["sugestoes-6"] = async c => await new AlimentoService(c).SugerirEmLoteAsync2(inputs.Select(i => new AlimentoImagem2 { Nome = i.Item1, Preparo = i.Item2 }).ToArray(), 15),
    ["busca-comum"] = async c => await new AlimentoService(c).ListarAsync(new() { Busca = "arroz cozido sem sal", TamanhoPagina = 20 }),
    ["busca-rara"] = async c => await new AlimentoService(c).ListarAsync(new() { Busca = "abiu", TamanhoPagina = 20 }),
    ["busca-ausente"] = async c => await new AlimentoService(c).ListarAsync(new() { Busca = "inexistentezzzz", TamanhoPagina = 20 }),
    ["detalhe"] = async c => await new AlimentoService(c).ObterAsync(ids[0]),
    ["historico"] = async c => await new RegistroRefeicaoService(c, new AlimentoService(c), new Storage()).ListarAsync(usuarioId, new() { Data = new DateOnly(2026, 10, 1), TamanhoPagina = 20 }),
    ["resumo"] = async c => await new RegistroRefeicaoService(c, new AlimentoService(c), new Storage()).ResumoDiarioAsync(usuarioId, new DateOnly(2026, 10, 1)),
    ["refeicao-detalhe"] = async c => await new RegistroRefeicaoService(c, new AlimentoService(c), new Storage()).ObterAsync(usuarioId, refeicaoId)
};
foreach (var n in new[] { 1, 6, 30 })
    scenarios["previa-" + n] = async c => await new RegistroRefeicaoService(c, new AlimentoService(c), new Storage()).PreviaAsync(usuarioId,
        new() { Descricao = "Prato publico", Itens = ids.Take(n).Select(id => new RefeicaoItemRequestDTO { AlimentoId = id, Gramas = 150 }).ToArray() });

var selected = Environment.GetEnvironmentVariable("BENCH_SCENARIOS")?.Split(',', StringSplitOptions.RemoveEmptyEntries);
if (selected is { Length: > 0 })
{
    if (selected.Any(s => !scenarios.ContainsKey(s))) throw new InvalidOperationException("Cenario desconhecido.");
    scenarios = scenarios.Where(s => selected.Contains(s.Key)).ToDictionary(s => s.Key, s => s.Value);
}

if (mode == "plans")
{
    var captures = new List<Measurement>();
    foreach (var (name, execute) in scenarios)
    {
        var m = new Measurement { Version = version, Foods = count, Scenario = name, Cache = "plan-capture" };
        await using var c = Context(m); await execute(c); captures.Add(m);
    }
    await PlanCapture.SaveAsync(connection, Path.Combine(output, $"{version}-{count}"), captures);
    Console.WriteLine($"Planos com parametros EF reais: {version}/{count}"); return;
}

var measurements = new List<Measurement>(); var samples = count > 6000 ? 5 : 30; var warmups = count > 6000 ? 1 : 5;
foreach (var (name, execute) in scenarios)
{
    foreach (var concurrency in new[] { 1, 5 })
    {
        for (var i = 0; i < warmups; i++) await Batch(false);
        for (var i = 0; i < samples; i++) await Batch(true);
        async Task Batch(bool measure)
        {
            var allocated = GC.GetTotalAllocatedBytes(true); var cpu = Process.GetCurrentProcess().TotalProcessorTime;
            var results = await Task.WhenAll(Enumerable.Range(0, concurrency).Select(async _ =>
            {
                var m = new Measurement { Version = version, Foods = count, Scenario = name, Concurrency = concurrency, Cache = "warm" };
                await using var c = Context(m); await c.Database.OpenConnectionAsync();
                var conn = (SqlConnection)c.Database.GetDbConnection(); conn.InfoMessage += (_, e) => m.AddStatistics(e.Message);
                await using (var cmd = conn.CreateCommand()) { cmd.CommandText = "SET LANGUAGE us_english; SET STATISTICS IO ON; SET STATISTICS TIME ON;"; await cmd.ExecuteNonQueryAsync(); }
                var timer = Stopwatch.StartNew(); var result = await execute(c); m.ElapsedMs = timer.Elapsed.TotalMilliseconds;
                m.ResponseBytes = JsonSerializer.SerializeToUtf8Bytes(result).Length;
                // Falha funcional invalida a amostra, nunca conta como melhoria.
                if (result is not null && result.GetType().GetProperty("Success")?.GetValue(result) is false)
                    throw new InvalidOperationException("Cenario falhou: " + name);
                if (result is Dictionary<Guid, AlimentoSugestaoDTO[]> suggestions && suggestions.Values.All(v => v.Length == 0))
                    throw new InvalidOperationException("Sugestoes comuns ausentes: fixture/indice invalidos.");
                return m;
            }));
            if (!measure) return;
            var bytes = GC.GetTotalAllocatedBytes(true) - allocated; var cpuMs = (Process.GetCurrentProcess().TotalProcessorTime - cpu).TotalMilliseconds;
            foreach (var m in results) { m.AllocatedBytesBatch = bytes; m.ProcessCpuMsBatch = cpuMs; measurements.Add(m); }
        }
    }
    Console.WriteLine($"Medido {version}/{count}/{name}");
}
// Cache SQL fria apenas na instancia EXCLUSIVA do benchmark. Cache de plano permanece quente.
foreach (var name in new[] { "sugestoes-6", "previa-6", "historico", "resumo" }.Where(scenarios.ContainsKey))
{
    await using var c = Context();
    await c.Database.ExecuteSqlRawAsync("CHECKPOINT; DBCC DROPCLEANBUFFERS WITH NO_INFOMSGS;");
    var m = new Measurement { Version = version, Foods = count, Scenario = name, Concurrency = 1, Cache = "cold-sql-single" };
    await using var cc = Context(m); await cc.Database.OpenConnectionAsync();
    var conn = (SqlConnection)cc.Database.GetDbConnection(); conn.InfoMessage += (_, e) => m.AddStatistics(e.Message);
    await using (var cmd = conn.CreateCommand()) { cmd.CommandText = "SET LANGUAGE us_english; SET STATISTICS IO ON; SET STATISTICS TIME ON;"; await cmd.ExecuteNonQueryAsync(); }
    var timer = Stopwatch.StartNew(); var result = await scenarios[name](cc); m.ElapsedMs = timer.Elapsed.TotalMilliseconds;
    m.ResponseBytes = JsonSerializer.SerializeToUtf8Bytes(result).Length; measurements.Add(m);
}
var directory = Path.Combine(output, $"{version}-{count}"); Directory.CreateDirectory(directory);
await File.WriteAllTextAsync(Path.Combine(directory, "measurements.json"), JsonSerializer.Serialize(measurements, new JsonSerializerOptions { WriteIndented = true }));
await PlanCapture.SaveAsync(connection, directory, measurements);
Console.WriteLine("Benchmark salvo: " + directory);

public sealed class TableSize { public string Tabela { get; set; } = ""; public long Kilobytes { get; set; } }
public sealed class Storage : IImagemRefeicaoStorage
{
    public bool Configurado => true;
    private readonly Dictionary<string, byte[]> images = [];
    public Task EnviarAsync(string path, byte[] data, string mime, CancellationToken ct = default) { images[path] = data; return Task.CompletedTask; }
    public Task<byte[]> LerAsync(string path, CancellationToken ct = default) => Task.FromResult(images[path]);
    public Task<FotoRefeicaoResponseDTO> AssinarAsync(string path, CancellationToken ct = default) => Task.FromResult(new FotoRefeicaoResponseDTO { Url = "https://fixture.invalid", ExpiraEmUtc = DateTime.UtcNow.AddMinutes(5) });
    public Task ExcluirAsync(string path, CancellationToken ct = default) { images.Remove(path); return Task.CompletedTask; }
}
