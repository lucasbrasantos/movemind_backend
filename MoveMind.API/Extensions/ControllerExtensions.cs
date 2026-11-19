using Microsoft.AspNetCore.Mvc;
using MoveMind.Util.Responses;
using System.Security.Claims;
using MoveMind.API.Middleware;

namespace MoveMind.API.Extensions
{
    public static class ControllerExtensions
    {
        public static IActionResult CreateResponse(this ControllerBase controller, ServiceResult result)
        {
            var status = GetHttpStatusCode(result);
            if (controller.HttpContext is { } context) context.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = ErrorCode(result);
            return status == StatusCodes.Status204NoContent ? controller.NoContent()
                : controller.StatusCode(status, CreateResponseObject(result));
        }

        public static IActionResult CreateResponse<T>(this ControllerBase controller, ServiceResult<T> result)
        {
            var status = GetHttpStatusCode(result);
            if (controller.HttpContext is { } context) context.Items[RequestDiagnosticsMiddleware.ErrorCodeItem] = ErrorCode(result);
            return status == StatusCodes.Status204NoContent ? controller.NoContent()
                : controller.StatusCode(status, CreateResponseObject(result));
        }

        public static ResponseObject<object> CreateResponseObject(ServiceResult result)
        {
            return new ResponseObject<object>
            {
                IsRequestSuccessful = result.Success,
                Message = result.Success ? result.Message : string.Empty,
                ErrorMessage = result.Success ? string.Empty : result.Message,
                ShowSuccessMessage = result.ShowSuccessMessage,
                Payload = null,
                Code = ErrorCode(result)
            };
        }

        public static ResponseObject<T> CreateResponseObject<T>(ServiceResult<T> result)
        {
            return new ResponseObject<T>
            {
                IsRequestSuccessful = result.Success,
                Message = result.Success ? result.Message : string.Empty,
                ErrorMessage = result.Success ? string.Empty : result.Message,
                ShowSuccessMessage = result.ShowSuccessMessage,
                Payload = result.Data,
                Code = ErrorCode(result)
            };
        }

        public static string? GetAspNetUserId(this ControllerBase controller)
        {
            return controller.User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        }

        public static int? GetUsuarioId(this ControllerBase controller)
        {
            var value = controller.User.FindFirst("usuarioId")?.Value;
            return int.TryParse(value, out var usuarioId) ? usuarioId : null;
        }

        public static string? GetUserEmail(this ControllerBase controller)
        {
            return controller.User.FindFirst(ClaimTypes.Email)?.Value;
        }

        private static string? ErrorCode(ServiceResult result) => result.Code ??
            (result.Success ? null : ResponseErrorCodes.ForStatus(GetHttpStatusCode(result)));

        private static int GetHttpStatusCode(ServiceResult result)
        {
            if (result.StatusCode.HasValue)
            {
                return result.StatusCode.Value;
            }

            return result.Type switch
            {
                ServiceResultType.Success => StatusCodes.Status200OK,
                ServiceResultType.Created => StatusCodes.Status201Created,
                ServiceResultType.NoContent => StatusCodes.Status204NoContent,
                ServiceResultType.ValidationError => StatusCodes.Status400BadRequest,
                ServiceResultType.Unauthorized => StatusCodes.Status401Unauthorized,
                ServiceResultType.Forbidden => StatusCodes.Status403Forbidden,
                ServiceResultType.NotFound => StatusCodes.Status404NotFound,
                ServiceResultType.Conflict => StatusCodes.Status409Conflict,
                ServiceResultType.Warning => StatusCodes.Status200OK,
                ServiceResultType.Error => StatusCodes.Status500InternalServerError,
                _ => result.Success ? StatusCodes.Status200OK : StatusCodes.Status400BadRequest
            };
        }
    }
}
