using System.Text;
using System.Text.Json;

namespace GHGEmissions.API.Middleware;

public class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        // Log request
        await LogRequest(context);

        // Capture original response body stream
        var originalBodyStream = context.Response.Body;

        using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "❌ EXCEPTION in request pipeline: {Message}", ex.Message);
            throw;
        }

        // Log response
        await LogResponse(context);

        // Copy response back to original stream
        await responseBody.CopyToAsync(originalBodyStream);
    }

    private async Task LogRequest(HttpContext context)
    {
        context.Request.EnableBuffering();

        var requestBody = string.Empty;
        if (context.Request.ContentLength > 0)
        {
            using var reader = new StreamReader(
                context.Request.Body,
                encoding: Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);

            requestBody = await reader.ReadToEndAsync();
            context.Request.Body.Position = 0;
        }

        var headers = context.Request.Headers
            .Where(h => !h.Key.Equals("Authorization", StringComparison.OrdinalIgnoreCase))
            .ToDictionary(h => h.Key, h => h.Value.ToString());

        _logger.LogInformation(
            "📥 REQUEST: {Method} {Path}\n" +
            "Headers: {Headers}\n" +
            "Body: {Body}",
            context.Request.Method,
            context.Request.Path,
            JsonSerializer.Serialize(headers),
            string.IsNullOrEmpty(requestBody) ? "(empty)" : requestBody
        );
    }

    private async Task LogResponse(HttpContext context)
    {
        context.Response.Body.Seek(0, SeekOrigin.Begin);
        var responseBody = await new StreamReader(context.Response.Body).ReadToEndAsync();
        context.Response.Body.Seek(0, SeekOrigin.Begin);

        var statusEmoji = context.Response.StatusCode switch
        {
            >= 200 and < 300 => "✅",
            >= 400 and < 500 => "⚠️",
            >= 500 => "❌",
            _ => "ℹ️"
        };

        var logLevel = context.Response.StatusCode switch
        {
            >= 400 and < 500 => LogLevel.Warning,
            >= 500 => LogLevel.Error,
            _ => LogLevel.Information
        };

        _logger.Log(
            logLevel,
            "{Emoji} RESPONSE: {StatusCode} {Method} {Path}\n" +
            "Body: {Body}",
            statusEmoji,
            context.Response.StatusCode,
            context.Request.Method,
            context.Request.Path,
            string.IsNullOrEmpty(responseBody) ? "(empty)" : responseBody
        );

        // Special logging for 400 Bad Request
        if (context.Response.StatusCode == 400)
        {
            _logger.LogWarning(
                "🔍 BAD REQUEST DETAILS:\n" +
                "Path: {Path}\n" +
                "Method: {Method}\n" +
                "Content-Type: {ContentType}\n" +
                "Response: {Response}",
                context.Request.Path,
                context.Request.Method,
                context.Request.ContentType,
                responseBody
            );
        }
    }
}

public static class RequestResponseLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseRequestResponseLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<RequestResponseLoggingMiddleware>();
    }
}
