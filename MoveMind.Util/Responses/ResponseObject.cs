namespace MoveMind.Util.Responses
{
    public class ResponseObject<T>
    {
        public bool IsRequestSuccessful { get; set; }
        public string Message { get; set; } = string.Empty;
        public string ErrorMessage { get; set; } = string.Empty;
        public bool ShowSuccessMessage { get; set; }
        public T? Payload { get; set; }
        public string? Code { get; set; }
    }
}
