using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MoveMind.API.Services;
using System.Net;
using System.Text.Json;
using Xunit;

namespace MoveMind.Tests.Auth;

public class AuthRateLimitingTests
{
    [Fact]
    public async Task DecimaPrimeiraRequisicaoPorIpRecebeEnvelope429EHeaderNaoPodeForjarIp()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Testing" });
        builder.Logging.ClearProviders();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddRateLimiter(AuthRateLimiting.Configure);
        await using var app = builder.Build();
        app.UseRouting(); app.UseRateLimiter();
        app.MapPost("/auth", () => Results.Ok()).RequireRateLimiting("auth");
        await app.StartAsync();
        var address = app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.Single();
        using var client = new HttpClient(new HttpClientHandler { UseProxy = false }) { BaseAddress = new Uri(address) };
        for (var i = 0; i < 10; i++)
            using (var response = await client.PostAsync("/auth", null)) Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        client.DefaultRequestHeaders.Add("X-Forwarded-For", "192.0.2.1");
        using var rejected = await client.PostAsync("/auth", null);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(60), rejected.Headers.RetryAfter!.Delta);
        using var json = JsonDocument.Parse(await rejected.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("isRequestSuccessful").GetBoolean());
        Assert.Equal("auth_rate_limited", json.RootElement.GetProperty("code").GetString());
        await app.StopAsync();
    }
}
