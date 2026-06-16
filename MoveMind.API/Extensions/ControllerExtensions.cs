using Microsoft.AspNetCore.Mvc;
using MoveMind.Util.Responses;
using System.Security.Claims;

namespace MoveMind.API.Extensions
{
    public static class ControllerExtensions
    {
        public static IActionResult CreateResponse(this ControllerBase controller, ServiceResult result)
        {
            return controller.StatusCode(result.StatusCode, CreateResponseObject(result));
        }

        public static IActionResult CreateResponse<T>(this ControllerBase controller, ServiceResult<T> result)
        {
            return controller.StatusCode(result.StatusCode, CreateResponseObject(result));
        }

        public static ResponseObject<object> CreateResponseObject(ServiceResult result)
        {
            return new ResponseObject<object>
            {
                IsRequestSuccessful = result.Success,
                Message = result.Success ? result.Message : string.Empty,
                ErrorMessage = result.Success ? string.Empty : result.Message,
                ShowSuccessMessage = result.ShowSuccessMessage,
                Payload = null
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
                Payload = result.Data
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
    }
}
