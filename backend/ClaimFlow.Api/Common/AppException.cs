namespace ClaimFlow.Api.Common;

public class AppException : Exception
{
    public int StatusCode { get; }
    public IReadOnlyDictionary<string, string[]>? Errors { get; }

    public AppException(string message, int statusCode = 400, IReadOnlyDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors;
    }

    public static AppException BadRequest(string message) => new(message, 400);
    public static AppException Forbidden(string message) => new(message, 403);
    public static AppException NotFound(string message) => new(message, 404);
    public static AppException Conflict(string message) => new(message, 409);
    public static AppException InvalidTransition(string message) => new(message, 422);
}

public static class ErrorCodes
{
    public const string ValidationFailed = "validation_failed";
    public const string Forbidden = "forbidden";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string InvalidTransition = "invalid_status_transition";
    public const string Unauthorized = "unauthorized";
    public const string Unexpected = "unexpected_error";
}
