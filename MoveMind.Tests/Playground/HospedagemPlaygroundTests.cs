using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using MoveMind.API.Extensions;
using System.Net;
using Xunit;

namespace MoveMind.Tests.Playground;

public class HospedagemPlaygroundTests
{
    private sealed class Fixture : IAsyncDisposable
    {
        private readonly string _base = Path.Combine(Path.GetTempPath(), "movemind-playground-tests");
        private readonly string _root;
        private readonly WebApplication _app;
        public HttpClient Http { get; }
        public Fixture(bool? enabled)
        {
            _root = Path.Combine(_base, Guid.NewGuid().ToString("N"));
            var assets = Path.Combine(_root, "wwwroot", "dev");
            Directory.CreateDirectory(Path.Combine(assets, "nutricao"));
            Directory.CreateDirectory(Path.Combine(assets, "shared"));
            File.WriteAllText(Path.Combine(assets, "nutricao", "index.html"), "<h1>Playground</h1>");
            File.WriteAllText(Path.Combine(assets, "shared", "sample.js"), "export const exemplo = true;");
            File.WriteAllText(Path.Combine(_root, "appsettings.json"), "{}");
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = _root });
            builder.Logging.ClearProviders();
            if (enabled.HasValue)
                builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["DeveloperDashboard:Enabled"] = enabled.ToString() });
            builder.WebHost.UseKestrel().UseUrls("http://127.0.0.1:0");
            _app = builder.Build();
            _app.UseDeveloperPlayground();
            _app.MapGet("/api/probe", () => "API preservada");
            _app.StartAsync().GetAwaiter().GetResult();
            Http = new HttpClient { BaseAddress = new Uri(_app.Urls.Single()) };
        }
        public async ValueTask DisposeAsync()
        {
            Http.Dispose();
            await _app.DisposeAsync();
            var resolved = Path.GetFullPath(_root);
            // Limpeza restrita ao diretório único criado por esta fixture.
            if (resolved.StartsWith(Path.GetFullPath(_base) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                Directory.Delete(resolved, recursive: true);
        }
    }
    [Theory]
    [InlineData(false)]
    [InlineData(null)]
    public async Task DesabilitadoNaoServePaginaNemAssets(bool? enabled)
    {
        await using var fixture = new Fixture(enabled);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Http.GetAsync("/dev/nutricao/")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Http.GetAsync("/dev/shared/sample.js")).StatusCode);
        Assert.Equal("API preservada", await fixture.Http.GetStringAsync("/api/probe"));
    }
    [Fact]
    public async Task HabilitadoServeDocumentoAssetsECabecalhosSemExporConfiguracao()
    {
        await using var fixture = new Fixture(true);
        var page = await fixture.Http.GetAsync("/dev/nutricao/");
        Assert.Equal(HttpStatusCode.OK, page.StatusCode);
        Assert.Equal("<h1>Playground</h1>", await page.Content.ReadAsStringAsync());
        Assert.Contains("no-store", page.Headers.CacheControl!.ToString());
        Assert.Contains("script-src 'self'", page.Headers.GetValues("Content-Security-Policy").Single());
        Assert.Equal("nosniff", page.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal(HttpStatusCode.OK, (await fixture.Http.GetAsync("/dev/shared/sample.js")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Http.GetAsync("/dev/appsettings.json")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await fixture.Http.GetAsync("/dev/missing.js")).StatusCode);
        Assert.Equal("API preservada", await fixture.Http.GetStringAsync("/api/probe"));
    }
}
