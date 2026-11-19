using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging.Abstractions;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Models.Others;
using MoveMind.DAO.Service;
using System.Diagnostics;
using System.Text.Json;

public static class Live
{
#if V21
    public static async Task RunWorkerAsync(string connection, string output, string version)
    {
        using var doc = JsonDocument.Parse(await File.ReadAllTextAsync(Environment.GetEnvironmentVariable("BENCH_CONFIG")!),
            new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var json = new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true };
        var geminiOptions = JsonSerializer.Deserialize<GeminiOptions>(doc.RootElement.GetProperty("Gemini").GetRawText(), json)!;
        var storageOptions = JsonSerializer.Deserialize<SupabaseOptions>(doc.RootElement.GetProperty("Supabase").GetRawText(), json)!;
        var analysisOptions = JsonSerializer.Deserialize<AnaliseRefeicaoOptions>(doc.RootElement.GetProperty("AnaliseRefeicao").GetRawText(), json)!;
        var images = Environment.GetEnvironmentVariable("BENCH_IMAGES")!.Split('|');
        if (images.Length != 3) throw new InvalidOperationException("Tres fotos obrigatorias.");
        using var handler = new Budget(); using var geminiHttp = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        using var storageHttp = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        var identification = new GeminiIdentificacaoImagemRefeicaoService(geminiHttp, Options.Create(geminiOptions));
        var storage = new SupabaseImagemRefeicaoStorage(storageHttp, Options.Create(storageOptions), Options.Create(analysisOptions));
        var results = new List<object>();
        foreach (var image in images)
        {
            await using var c = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
            var user = await c.Usuarios.SingleAsync(u => u.AspNetUser.Email == "v21.qa.20261017@example.test");
            if (await c.AnalisesImagemRefeicao.AnyAsync(a => a.Estado == MoveMind.Util.Enums.EstadoAnaliseRefeicao.Pendente))
                throw new InvalidOperationException("Nao processar fila preexistente durante a avaliacao limitada.");
            var service = new AnaliseRefeicaoService(c, storage, identification, new AlimentoService(c), Options.Create(analysisOptions),
                NullLogger<AnaliseRefeicaoService>.Instance, Options.Create(geminiOptions), Options.Create(storageOptions));
            var mime = Path.GetExtension(image).ToLowerInvariant() == ".png" ? "image/png" : Path.GetExtension(image).ToLowerInvariant() == ".webp" ? "image/webp" : "image/jpeg";
            var timer = Stopwatch.StartNew(); var before = handler.Calls;
            var created = await service.CriarAsync(user.Id, Guid.NewGuid(), await File.ReadAllBytesAsync(image), mime);
            if (!created.Success) throw new InvalidOperationException("Upload real recusado.");
            await service.ProcessarProximaAsync2(); var result = await service.ObterAsync(user.Id, created.Data!.Id);
            results.Add(new { image = Path.GetFileName(image), version, elapsedMs = timer.Elapsed.TotalMilliseconds,
                calls = handler.Calls - before, analysis = result.Data });
            await File.WriteAllTextAsync(Path.Combine(output, "live-2.1-worker.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
            Console.WriteLine($"Worker live: analise {created.Data.Id}, {result.Data!.EstadoNome}, chamadas totais {handler.Calls}");
        }
    }
#endif
    public static async Task RunAsync(string connection, string output, string version)
    {
        var configPath = Environment.GetEnvironmentVariable("BENCH_CONFIG") ?? throw new InvalidOperationException("BENCH_CONFIG ausente");
        var images = (Environment.GetEnvironmentVariable("BENCH_IMAGES") ?? "").Split('|', StringSplitOptions.RemoveEmptyEntries);
        if (images.Length != 3) throw new InvalidOperationException("Exatamente tres fotos exigidas, maximo nove chamadas.");
        using var document = JsonDocument.Parse(await File.ReadAllTextAsync(configPath), new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
        var opts = JsonSerializer.Deserialize<GeminiOptions>(document.RootElement.GetProperty("Gemini").GetRawText(),
            new JsonSerializerOptions { ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
        using var handler = new Budget(); using var http = new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan };
        var provider = new GeminiIdentificacaoImagemRefeicaoService(http, Options.Create(opts));
        var results = new List<object>();
        foreach (var image in images)
        {
            var timer = Stopwatch.StartNew(); var before = handler.Calls;
            try
            {
                await using var c = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>().UseSqlServer(connection).Options);
                var bytes = await File.ReadAllBytesAsync(image); var mime = Path.GetExtension(image).ToLowerInvariant() is ".png" ? "image/png" : Path.GetExtension(image).ToLowerInvariant() is ".webp" ? "image/webp" : "image/jpeg";
                var session = await provider.IdentificarAsync2(bytes, mime);
                var candidates = await new AlimentoService(c).SugerirEmLoteAsync2(session.Alimentos, 15);
                var correlation = await provider.CorrelacionarAsync2(session, candidates);
                var estimate = correlation.Itens.Where(i => i.Decisao == "EstimarIA").Select(i => i.ItemId).ToArray();
                var estimates = estimate.Length == 0 ? [] : await provider.EstimarNutrientesAsync2(session, estimate);
                results.Add(new { image = Path.GetFileName(image), version, model = session.Modelo, elapsedMs = timer.Elapsed.TotalMilliseconds,
                    calls = handler.Calls - before, detected = session.Alimentos.Select(a => new { a.ItemId, a.Nome, a.Preparo, a.GramasEstimados }),
                    correlation = correlation.Itens, estimates = estimates.Select(e => new { e.ItemId, e.Nutrientes }),
                    candidateCounts = candidates.Select(k => new { itemId = k.Key, count = k.Value.Length }) });
            }
            catch (Exception ex)
            {
                results.Add(new { image = Path.GetFileName(image), version, elapsedMs = timer.Elapsed.TotalMilliseconds, calls = handler.Calls - before,
                    failure = ex is IntegracaoAlimentacaoException e ? e.Codigo : ex.GetType().Name });
            }
            Console.WriteLine($"Live {version}: foto {results.Count}, chamadas acumuladas {handler.Calls}");
        }
        await File.WriteAllTextAsync(Path.Combine(output, $"live-{version}.json"), JsonSerializer.Serialize(results, new JsonSerializerOptions { WriteIndented = true }));
    }
    private sealed class Budget : DelegatingHandler
    {
        public int Calls;
        private readonly int limit = Math.Clamp(int.TryParse(Environment.GetEnvironmentVariable("BENCH_LIVE_MAX_CALLS"), out var n) ? n : 9, 1, 9);
        public Budget() : base(new HttpClientHandler()) { }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            if (Calls >= limit) throw new InvalidOperationException("Orcamento de chamadas excedido.");
            Calls++;
            return SendSafeAsync(request, ct);
        }
        private async Task<HttpResponseMessage> SendSafeAsync(HttpRequestMessage request, CancellationToken ct)
        {
            var response = await base.SendAsync(request, ct);
            if (!response.IsSuccessStatusCode)
            {
                using var doc = JsonDocument.Parse(await response.Content.ReadAsStringAsync(ct));
                if (doc.RootElement.TryGetProperty("error", out var error) && error.TryGetProperty("message", out var message))
                {
                    var text = message.GetString() ?? "";
                    foreach (var key in request.Headers.GetValues("x-goog-api-key")) text = text.Replace(key, "[credencial]");
                    text = System.Text.RegularExpressions.Regex.Replace(text, @"https?://\S+|[A-Za-z0-9/+]{80,}={0,2}", "[omitido]");
                    Console.WriteLine("Provedor HTTP " + (int)response.StatusCode + ": " + text[..Math.Min(1200, text.Length)]);
                }
            }
            return response;
        }
    }
}
