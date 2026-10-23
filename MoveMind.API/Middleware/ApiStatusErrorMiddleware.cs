using MoveMind.Util.Responses;

namespace MoveMind.API.Middleware;

/// <summary>Completes framework failures without replacing controller envelopes or 204 responses.</summary>
public sealed class ApiStatusErrorMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        await next(context);
        var response = context.Response;
        if (!context.Request.Path.StartsWithSegments("/api/v1") || response.HasStarted ||
            response.StatusCode < 400 || response.StatusCode > 599 ||
            response.ContentLength is > 0 || !string.IsNullOrEmpty(response.ContentType)) return;
        var code = response.StatusCode == 404 && context.GetEndpoint() is null
            ? "endpoint_not_found" : ResponseErrorCodes.ForStatus(response.StatusCode);
        context.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = code;
        response.ContentLength = null;
        await response.WriteAsJsonAsync(new ResponseObject<object>
        {
            IsRequestSuccessful = false,
            Code = code,
            ErrorMessage = response.StatusCode switch
            {
                401 => "Sua sessão não está disponível. Entre novamente.",
                403 => "Esta ação não está permitida para sua conta.",
                404 => "Este serviço não está disponível.",
                429 => "Muitas solicitações. Aguarde antes de tentar novamente.",
                >= 500 => "Não foi possível concluir agora. Tente novamente em instantes.",
                _ => "Confira os dados e tente novamente."
            }
        }, context.RequestAborted);
    }
}
