using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace GHGEmissions.API.Middleware;

/// <summary>
/// Global exception handling middleware to catch and handle all unhandled exceptions
/// </summary>
public class GlobalExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlingMiddleware> _logger;

    public GlobalExceptionHandlingMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlingMiddleware> logger)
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
        catch (Exception ex)
        {
            _logger.LogError(ex, "An unhandled exception occurred: {Message}", ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/json";

        var problemDetails = exception switch
        {
            ArgumentNullException argNullEx => CreateProblemDetails(
                context,
                HttpStatusCode.BadRequest,
                "Bad Request",
                argNullEx.Message,
                "ARGUMENT_NULL"
            ),
            ArgumentException argEx => CreateProblemDetails(
                context,
                HttpStatusCode.BadRequest,
                "Bad Request",
                argEx.Message,
                "INVALID_ARGUMENT"
            ),
            InvalidOperationException invalidOpEx => CreateProblemDetails(
                context,
                HttpStatusCode.BadRequest,
                "Invalid Operation",
                invalidOpEx.Message,
                "INVALID_OPERATION"
            ),
            KeyNotFoundException keyNotFoundEx => CreateProblemDetails(
                context,
                HttpStatusCode.NotFound,
                "Not Found",
                keyNotFoundEx.Message,
                "RESOURCE_NOT_FOUND"
            ),
            UnauthorizedAccessException unauthorizedEx => CreateProblemDetails(
                context,
                HttpStatusCode.Forbidden,
                "Forbidden",
                unauthorizedEx.Message,
                "FORBIDDEN"
            ),
            FileNotFoundException fileNotFoundEx => CreateProblemDetails(
                context,
                HttpStatusCode.NotFound,
                "File Not Found",
                fileNotFoundEx.Message,
                "FILE_NOT_FOUND"
            ),
            _ => CreateProblemDetails(
                context,
                HttpStatusCode.InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred. Please try again later.",
                "INTERNAL_ERROR"
            )
        };

        context.Response.StatusCode = problemDetails.Status ?? (int)HttpStatusCode.InternalServerError;

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(problemDetails, options);
        await context.Response.WriteAsync(json);
    }

    private static ProblemDetails CreateProblemDetails(
        HttpContext context,
        HttpStatusCode statusCode,
        string title,
        string detail,
        string errorCode)
    {
        return new ProblemDetails
        {
            Status = (int)statusCode,
            Title = title,
            Detail = detail,
            Instance = context.Request.Path,
            Type = $"https://httpstatuses.com/{(int)statusCode}",
            Extensions =
            {
                ["errorCode"] = errorCode,
                ["timestamp"] = DateTime.UtcNow
            }
        };
    }
}

/// <summary>
/// Extension method to register the global exception handling middleware
/// </summary>
public static class GlobalExceptionHandlingMiddlewareExtensions
{
    public static IApplicationBuilder UseGlobalExceptionHandling(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<GlobalExceptionHandlingMiddleware>();
    }
}
