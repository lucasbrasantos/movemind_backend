using MoveMind.Util.Responses;

namespace MoveMind.API.Middleware
{
    public class ExceptionHandlingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<ExceptionHandlingMiddleware> _logger;

        public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            try
            {
                await _next(context);
            }
            catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex)
            {
                try
                {
                    _logger.LogError("Falha interna {ExceptionType}. RequestId {RequestId}. Stack {Stack}",
                        ex.GetType().Name, context.TraceIdentifier, ex.StackTrace);
                }
                catch { }

                if (context.Response.HasStarted)
                {
                    throw;
                }

                context.Response.Clear();
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                context.Response.ContentType = "application/json";
                context.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = "internal_error";

                var response = new ResponseObject<object>
                {
                    IsRequestSuccessful = false,
                    ErrorMessage = "Não foi possível concluir agora. Tente novamente em instantes.",
                    Code = "internal_error",
                    Payload = null
                };

                await context.Response.WriteAsJsonAsync(response, context.RequestAborted);
            }
        }
    }
}
