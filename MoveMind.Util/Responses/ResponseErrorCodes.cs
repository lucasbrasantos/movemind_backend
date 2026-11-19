namespace MoveMind.Util.Responses;

public static class ResponseErrorCodes
{
    public const string MealNotFound = "meal_not_found";
    public const string MealRequestNotFound = "meal_request_not_found";
    public const string AnalysisNotFound = "meal_analysis_not_found";
    public const string AnalysisRequestNotFound = "meal_analysis_request_not_found";

    public static string ForStatus(int status) => status switch
    {
        400 or 422 => "validation_failed",
        401 => "unauthorized",
        403 => "forbidden",
        404 => "resource_not_found",
        409 => "conflict",
        429 => "rate_limited",
        >= 500 => "internal_error",
        _ => "operation_failed"
    };
}
