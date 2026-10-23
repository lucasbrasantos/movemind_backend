namespace MoveMind.Util.Responses
{
    public class ServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public ServiceResultType Type { get; set; } = ServiceResultType.Success;
        public bool ShowSuccessMessage { get; set; }
        public int? StatusCode { get; set; }
        public string? Code { get; set; }

        public static ServiceResult New(
            bool success,
            string message = "",
            ServiceResultType type = ServiceResultType.Success,
            bool showSuccessMessage = false,
            int? statusCode = null)
        {
            return new ServiceResult
            {
                Success = success,
                Message = message,
                Type = type,
                ShowSuccessMessage = showSuccessMessage,
                StatusCode = statusCode
            };
        }

        public static ServiceResult Ok(string message = "", bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, ServiceResultType.Success, showSuccessMessage, statusCode);

        public static ServiceResult Created(string message = "", bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, ServiceResultType.Created, showSuccessMessage, statusCode);

        public static ServiceResult NoContent(string message = "", int? statusCode = null) =>
            New(true, message, ServiceResultType.NoContent, false, statusCode);

        public static ServiceResult Fail(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.ValidationError, false, statusCode);

        public static ServiceResult ValidationError(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.ValidationError, false, statusCode);

        public static ServiceResult Unauthorized(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.Unauthorized, false, statusCode);

        public static ServiceResult Forbidden(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.Forbidden, false, statusCode);

        public static ServiceResult NotFound(string message, int? statusCode = null, string? code = null) =>
            new() { Success = false, Message = message, Type = ServiceResultType.NotFound, StatusCode = statusCode, Code = code };

        public static ServiceResult Conflict(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.Conflict, false, statusCode);

        public static ServiceResult Warning(string message, bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, ServiceResultType.Warning, showSuccessMessage, statusCode);

        public static ServiceResult Error(string message, int? statusCode = null) =>
            New(false, message, ServiceResultType.Error, false, statusCode);
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; set; }

        public static ServiceResult<T> New(
            bool success,
            string message = "",
            T? data = default,
            ServiceResultType type = ServiceResultType.Success,
            bool showSuccessMessage = false,
            int? statusCode = null)
        {
            return new ServiceResult<T>
            {
                Success = success,
                Message = message,
                Type = type,
                ShowSuccessMessage = showSuccessMessage,
                StatusCode = statusCode,
                Data = data
            };
        }

        public static ServiceResult<T> Ok(T data, string message = "", bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, data, ServiceResultType.Success, showSuccessMessage, statusCode);

        public static ServiceResult<T> Created(T data, string message = "", bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, data, ServiceResultType.Created, showSuccessMessage, statusCode);

        public new static ServiceResult<T> NoContent(string message = "", int? statusCode = null) =>
            New(true, message, default, ServiceResultType.NoContent, false, statusCode);

        public new static ServiceResult<T> Fail(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.ValidationError, false, statusCode);

        public new static ServiceResult<T> ValidationError(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.ValidationError, false, statusCode);

        public new static ServiceResult<T> Unauthorized(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.Unauthorized, false, statusCode);

        public new static ServiceResult<T> Forbidden(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.Forbidden, false, statusCode);

        public new static ServiceResult<T> NotFound(string message, int? statusCode = null, string? code = null) =>
            new() { Success = false, Message = message, Type = ServiceResultType.NotFound, StatusCode = statusCode, Code = code };

        public new static ServiceResult<T> Conflict(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.Conflict, false, statusCode);

        public static ServiceResult<T> Warning(string message, T? data = default, bool showSuccessMessage = false, int? statusCode = null) =>
            New(true, message, data, ServiceResultType.Warning, showSuccessMessage, statusCode);

        public new static ServiceResult<T> Error(string message, int? statusCode = null) =>
            New(false, message, default, ServiceResultType.Error, false, statusCode);
    }
}
