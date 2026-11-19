using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using MoveMind.API.Extensions;
using MoveMind.API.Middleware;
using MoveMind.DAO.Data;
using MoveMind.DAO.Models.API;
using MoveMind.DAO.Service;
using MoveMind.Util.Responses;
using Xunit;

namespace MoveMind.Tests.Alimentacao;

public class ErrorContractTests
{
    [Theory]
    [InlineData(400, "validation_failed")]
    [InlineData(401, "unauthorized")]
    [InlineData(403, "forbidden")]
    [InlineData(404, "resource_not_found")]
    [InlineData(409, "conflict")]
    [InlineData(429, "rate_limited")]
    [InlineData(503, "internal_error")]
    public void DefaultCodesPreserveStatusAndExistingCodes(int status, string code)
    {
        var response = ControllerExtensions.CreateResponseObject(ServiceResult.Fail("Public message", status));
        Assert.Equal(code, response.Code);
        var existing = ServiceResult.Fail("Existing", status);
        existing.Code = "email_confirmation_required";
        Assert.Equal(existing.Code, ControllerExtensions.CreateResponseObject(existing).Code);
    }

    private static DefaultHttpContext Context()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/api/v1/auth/login";
        context.Request.QueryString = new QueryString("?password=never-log-me");
        context.Response.Body = new MemoryStream();
        return context;
    }

    [Theory]
    [InlineData("f573c474-8c22-4206-b897-5585ab1e436d", true)]
    [InlineData("do-not-echo-me", false)]
    public async Task RequestIdIsValidatedAndDiagnosticsDoNotReadValues(string supplied, bool echoed)
    {
        var context = Context();
        context.Request.Headers[RequestDiagnosticsMiddleware.Header] = supplied;
        context.Request.Headers.Authorization = "Bearer private-token";
        var logger = new CaptureLogger<RequestDiagnosticsMiddleware>();
        await new RequestDiagnosticsMiddleware(_ => Task.CompletedTask, logger).InvokeAsync(context);
        var id = context.Response.Headers[RequestDiagnosticsMiddleware.Header].ToString();
        Assert.True(Guid.TryParseExact(id, "D", out _));
        Assert.Equal(echoed, supplied == id);
        Assert.DoesNotContain("never-log-me", logger.Text);
        Assert.DoesNotContain("private-token", logger.Text);
    }

    [Fact]
    public async Task DiagnosticsFailureDoesNotChangeSuccess()
    {
        var context = Context();
        await new RequestDiagnosticsMiddleware(_ => Task.CompletedTask,
            new CaptureLogger<RequestDiagnosticsMiddleware> { Throw = true }).InvokeAsync(context);
        Assert.Equal(200, context.Response.StatusCode);
    }

    [Fact]
    public async Task Framework404IsNotAnEntityAbsenceAndPreservesRetryAfter()
    {
        var context = Context();
        await new ApiStatusErrorMiddleware(c =>
        {
            c.Response.StatusCode = 404;
            c.Response.ContentLength = 0;
            c.Response.Headers.RetryAfter = "15";
            return Task.CompletedTask;
        }).InvokeAsync(context);
        context.Response.Body.Position = 0;
        using var body = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal("endpoint_not_found", body.RootElement.GetProperty("code").GetString());
        Assert.False(body.RootElement.GetProperty("isRequestSuccessful").GetBoolean());
        Assert.Equal("15", context.Response.Headers.RetryAfter.ToString());
    }

    [Fact]
    public async Task MiddlewareDoesNotAddBodyTo204OrReplaceControllerEnvelope()
    {
        foreach (var status in new[] { 204, 409 })
        {
            var context = Context();
            await new ApiStatusErrorMiddleware(async c =>
            {
                c.Response.StatusCode = status;
                if (status == 409) await c.Response.WriteAsJsonAsync(new { code = "business_conflict" });
            }).InvokeAsync(context);
            context.Response.Body.Position = 0;
            var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
            if (status == 204) Assert.Empty(text);
            else Assert.Contains("business_conflict", text);
        }
    }

    [Fact]
    public async Task UnexpectedExceptionUsesCamelCaseAndDoesNotExposeItsMessage()
    {
        var context = Context();
        var logger = new CaptureLogger<ExceptionHandlingMiddleware>();
        var errors = new ExceptionHandlingMiddleware(_ => throw new InvalidOperationException("private-provider-body"), logger);
        await new RequestDiagnosticsMiddleware(errors.InvokeAsync,
            NullLogger<RequestDiagnosticsMiddleware>.Instance).InvokeAsync(context);
        context.Response.Body.Position = 0;
        var text = await new StreamReader(context.Response.Body).ReadToEndAsync();
        using var body = JsonDocument.Parse(text);
        Assert.Equal(500, context.Response.StatusCode);
        Assert.Equal("internal_error", body.RootElement.GetProperty("code").GetString());
        Assert.DoesNotContain("private-provider-body", text + logger.Text);
        Assert.True(Guid.TryParse(context.Response.Headers[RequestDiagnosticsMiddleware.Header], out _));
    }

    [Fact]
    public async Task MealRecoveryLookupsHaveDistinctAbsenceCodes()
    {
        await using var db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var meals = new RegistroRefeicaoService(db, null!, null!);
        Assert.Equal(ResponseErrorCodes.MealNotFound, (await meals.ObterAsync(7, 1)).Code);
        Assert.Equal(ResponseErrorCodes.MealRequestNotFound, (await meals.ObterPorRequisicaoAsync(7, Guid.NewGuid())).Code);
        var analyses = new AnaliseRefeicaoService(db, null!, null!, null!,
            Options.Create(new AnaliseRefeicaoOptions()), NullLogger<AnaliseRefeicaoService>.Instance,
            Options.Create(new GeminiOptions()), Options.Create(new SupabaseOptions()));
        Assert.Equal(ResponseErrorCodes.AnalysisNotFound, (await analyses.ObterAsync(7, 1)).Code);
        Assert.Equal(ResponseErrorCodes.AnalysisRequestNotFound, (await analyses.ObterPorRequisicaoAsync(7, Guid.NewGuid())).Code);
    }

    private sealed class CaptureLogger<T> : ILogger<T>
    {
        public string Text = "";
        public bool Throw;
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel level) => true;
        public void Log<TState>(LogLevel level, EventId id, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            if (Throw) throw new InvalidOperationException();
            Text += formatter(state, exception);
        }
    }
}
