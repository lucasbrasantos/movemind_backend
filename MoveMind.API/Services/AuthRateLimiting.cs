using Microsoft.AspNetCore.RateLimiting;
using MoveMind.Util.Responses;
using System.Threading.RateLimiting;
using MoveMind.API.Middleware;

namespace MoveMind.API.Services;

public static class AuthRateLimiting
{
    public static void Configure(RateLimiterOptions options)
    {
        options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1), QueueLimit = 0, AutoReplenishment = true }));
        options.OnRejected = async (context, ct) =>
        {
            context.HttpContext.Response.StatusCode = 429;
            context.HttpContext.Response.Headers.RetryAfter = "60";
            context.HttpContext.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = "auth_rate_limited";
            await context.HttpContext.Response.WriteAsJsonAsync(new ResponseObject<object>
            {
                IsRequestSuccessful = false, Code = "auth_rate_limited", ErrorMessage = "Muitas solicitações. Aguarde um minuto e tente novamente."
            }, ct);
        };
    }
}
