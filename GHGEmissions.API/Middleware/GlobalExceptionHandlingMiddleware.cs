using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Core.DTOs;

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

        var statusCode = exception switch
        {
            ArgumentNullException => HttpStatusCode.BadRequest,
            ArgumentException => HttpStatusCode.BadRequest,
            InvalidOperationException => HttpStatusCode.BadRequest,
            KeyNotFoundException => HttpStatusCode.NotFound,
            UnauthorizedAccessException => HttpStatusCode.Forbidden,
            FileNotFoundException => HttpStatusCode.NotFound,
            _ => HttpStatusCode.InternalServerError
        };

        context.Response.StatusCode = (int)statusCode;

        var message = exception switch
        {
            ArgumentNullException => "Yêu cầu không hợp lệ (Argument Null)",
            ArgumentException => "Yêu cầu không hợp lệ (Argument Exception)",
            InvalidOperationException => "Thao tác không hợp lệ",
            KeyNotFoundException => "Không tìm thấy tài nguyên yêu cầu",
            UnauthorizedAccessException => "Không có quyền truy cập",
            FileNotFoundException => "Không tìm thấy tệp yêu cầu",
            _ => "Đã xảy ra lỗi hệ thống nghiêm trọng"
        };

        var errors = new List<string> { exception.Message };
        if (exception.InnerException != null)
        {
            errors.Add(exception.InnerException.Message);
        }

        var apiResponse = ApiResponseDto<object>.ErrorResponse(message, errors);

        var options = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        var json = JsonSerializer.Serialize(apiResponse, options);
        await context.Response.WriteAsync(json);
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
