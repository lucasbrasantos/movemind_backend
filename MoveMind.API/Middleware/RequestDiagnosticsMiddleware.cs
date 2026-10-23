using Microsoft.AspNetCore.Routing;
using Serilog.Context;
using System.Diagnostics;
using MoveMind.Util.Responses;

namespace MoveMind.API.Middleware;

public sealed class RequestDiagnosticsMiddleware(RequestDelegate next, ILogger<RequestDiagnosticsMiddleware> logger)
{
    public const string Header = "X-Request-ID";
    public const string ErrorCodeItem = "MoveMind.ErrorCode";

    public async Task InvokeAsync(HttpContext context)
    {
        var supplied = context.Request.Headers[Header];
        context.TraceIdentifier = supplied.Count == 1 && Guid.TryParseExact(supplied[0], "D", out var id)
            ? id.ToString("D") : Guid.NewGuid().ToString("D");
        context.Response.Headers[Header] = context.TraceIdentifier;
        context.Response.OnStarting(() =>
        {
            context.Response.Headers[Header] = context.TraceIdentifier;
            return Task.CompletedTask;
        });
        var elapsed = Stopwatch.StartNew();
        using var scope = LogContext.PushProperty("RequestId", context.TraceIdentifier);
        try { await next(context); }
        finally
        {
            if (!context.Response.HasStarted) context.Response.Headers[Header] = context.TraceIdentifier;
            // Never record query strings, submitted values, headers or provider bodies.
            var route = (context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText ?? "unmatched";
            try
            {
                logger.LogInformation("HTTP {Method} {Route} {StatusCode} {Category} {ErrorCode} in {ElapsedMs}ms. RequestId {RequestId}",
                    context.Request.Method, route, context.Response.StatusCode,
                    context.Response.StatusCode < 400 ? "success" : ResponseErrorCodes.ForStatus(context.Response.StatusCode),
                    context.Items[ErrorCodeItem] as string, elapsed.ElapsedMilliseconds, context.TraceIdentifier);
            }
            catch { /* Diagnostics must not change a completed operation. */ }
        }
    }
}
