namespace MoveMind.Util.Responses
{
    public class ServiceResult
    {
        public bool Success { get; set; }
        public string Message { get; set; } = string.Empty;
        public int StatusCode { get; set; } = 200;
        public bool ShowSuccessMessage { get; set; }

        public static ServiceResult Ok(string message = "", int statusCode = 200, bool showSuccessMessage = false)
        {
            return new ServiceResult
            {
                Success = true,
                Message = message,
                StatusCode = statusCode,
                ShowSuccessMessage = showSuccessMessage
            };
        }

        public static ServiceResult Fail(string message, int statusCode = 400)
        {
            return new ServiceResult
            {
                Success = false,
                Message = message,
                StatusCode = statusCode
            };
        }
    }

    public class ServiceResult<T> : ServiceResult
    {
        public T? Data { get; set; }

        public static ServiceResult<T> Ok(T data, string message = "", int statusCode = 200, bool showSuccessMessage = false)
        {
            return new ServiceResult<T>
            {
                Success = true,
                Message = message,
                StatusCode = statusCode,
                ShowSuccessMessage = showSuccessMessage,
                Data = data
            };
        }

        public new static ServiceResult<T> Fail(string message, int statusCode = 400)
        {
            return new ServiceResult<T>
            {
                Success = false,
                Message = message,
                StatusCode = statusCode
            };
        }
    }
}
