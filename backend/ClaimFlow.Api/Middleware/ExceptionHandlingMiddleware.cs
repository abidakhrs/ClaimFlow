using System.Net;
using System.Text.Json;
using ClaimFlow.Api.Common;

namespace ClaimFlow.Api.Middleware;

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
        catch (AppException ex)
        {
            _logger.LogInformation("Handled application error: {Message}", ex.Message);
            await WriteErrorAsync(context, ex.StatusCode, MapErrorCode(ex.StatusCode), ex.Message, ex.Errors);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception processing {Path}", context.Request.Path);
            await WriteErrorAsync(context, (int)HttpStatusCode.InternalServerError, ErrorCodes.Unexpected,
                "An unexpected error occurred.", null);
        }
    }

    private static string MapErrorCode(int statusCode) => statusCode switch
    {
        400 => ErrorCodes.ValidationFailed,
        403 => ErrorCodes.Forbidden,
        404 => ErrorCodes.NotFound,
        409 => ErrorCodes.Conflict,
        422 => ErrorCodes.InvalidTransition,
        _ => ErrorCodes.Unexpected
    };

    private static async Task WriteErrorAsync(HttpContext context, int statusCode, string error,
        string message, IReadOnlyDictionary<string, string[]>? errors)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var body = JsonSerializer.Serialize(new { error, message, errors }, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        await context.Response.WriteAsync(body);
    }
}
