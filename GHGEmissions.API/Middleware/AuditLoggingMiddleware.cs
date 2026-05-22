using System.Security.Claims;
using System.Text;
using System.Text.Json;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using Microsoft.AspNetCore.Http;

namespace GHGEmissions.API.Middleware;

/// <summary>
/// Middleware to intercept all API calls and log them for audit purposes
/// </summary>
public class AuditLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<AuditLoggingMiddleware> _logger;

    public AuditLoggingMiddleware(RequestDelegate next, ILogger<AuditLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context, IAuditLogRepository auditLogRepository)
    {
        // Only log API calls (not static files, health checks, etc.)
        if (!context.Request.Path.StartsWithSegments("/api"))
        {
            await _next(context);
            return;
        }

        // Skip GET requests (read operations) - only log modifications
        if (context.Request.Method == HttpMethods.Get)
        {
            await _next(context);
            return;
        }

        // Capture request body
        var requestBody = await CaptureRequestBodyAsync(context.Request);

        // Store original response body stream
        var originalBodyStream = context.Response.Body;

        try
        {
            // Create a new memory stream to capture the response
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            // Execute the next middleware
            await _next(context);

            // Capture response body
            var responseBodyText = await CaptureResponseBodyAsync(responseBody);

            // Log the audit entry if the request was successful
            if (context.Response.StatusCode >= 200 && context.Response.StatusCode < 300)
            {
                await LogAuditEntryAsync(context, requestBody, responseBodyText, auditLogRepository);
            }

            // Copy the response back to the original stream
            await responseBody.CopyToAsync(originalBodyStream);
        }
        finally
        {
            context.Response.Body = originalBodyStream;
        }
    }

    private async Task<string> CaptureRequestBodyAsync(HttpRequest request)
    {
        try
        {
            request.EnableBuffering();
            
            using var reader = new StreamReader(
                request.Body,
                encoding: Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                bufferSize: 1024,
                leaveOpen: true);
            
            var body = await reader.ReadToEndAsync();
            request.Body.Position = 0;
            
            return body;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to capture request body");
            return string.Empty;
        }
    }

    private async Task<string> CaptureResponseBodyAsync(MemoryStream responseBody)
    {
        try
        {
            responseBody.Seek(0, SeekOrigin.Begin);
            var text = await new StreamReader(responseBody).ReadToEndAsync();
            responseBody.Seek(0, SeekOrigin.Begin);
            return text;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to capture response body");
            return string.Empty;
        }
    }

    private async Task LogAuditEntryAsync(
        HttpContext context,
        string requestBody,
        string responseBody,
        IAuditLogRepository auditLogRepository)
    {
        try
        {
            // Get user ID from claims
            var userIdClaim = context.User.FindFirst(ClaimTypes.NameIdentifier);
            if (userIdClaim == null || !int.TryParse(userIdClaim.Value, out var userId))
            {
                // Skip logging if user is not authenticated
                return;
            }

            // Determine action based on HTTP method
            var action = context.Request.Method switch
            {
                "POST" => "CREATE",
                "PUT" => "UPDATE",
                "PATCH" => "UPDATE",
                "DELETE" => "DELETE",
                _ => context.Request.Method
            };

            // Extract table name and record ID from the path
            var (tableName, recordId) = ExtractTableAndRecordId(context.Request.Path);

            var auditLog = new AuditLog
            {
                UserId = userId,
                Action = action,
                TableAffected = TruncateString(tableName, 100),
                RecordId = recordId, // Use 0 for CREATE operations, actual ID for UPDATE/DELETE
                ChangesBefore = action == "UPDATE" || action == "DELETE" ? TruncateString(requestBody, 4000) : null,
                ChangesAfter = action == "CREATE" || action == "UPDATE" ? TruncateString(responseBody, 4000) : null,
                Timestamp = DateTime.UtcNow
            };

            await auditLogRepository.AddAsync(auditLog);
        }
        catch (Exception ex)
        {
            // Log the error but don't fail the request
            _logger.LogError(ex, "Failed to create audit log entry");
        }
    }

    private (string? tableName, int recordId) ExtractTableAndRecordId(PathString path)
    {
        // Parse path like "/api/activities/123" or "/api/activities"
        var segments = path.Value?.Split('/', StringSplitOptions.RemoveEmptyEntries) ?? Array.Empty<string>();
        
        if (segments.Length < 2)
        {
            return (null, 0);
        }

        // Get the controller name (e.g., "activities")
        var tableName = segments[1];
        
        // Try to get the record ID if present
        var recordId = 0;
        if (segments.Length >= 3 && int.TryParse(segments[2], out var id))
        {
            recordId = id;
        }

        return (tableName, recordId);
    }

    private string? TruncateString(string? value, int maxLength)
    {
        if (string.IsNullOrEmpty(value)) return value;
        return value.Length <= maxLength ? value : value.Substring(0, maxLength);
    }
}

/// <summary>
/// Extension method to register the audit logging middleware
/// </summary>
public static class AuditLoggingMiddlewareExtensions
{
    public static IApplicationBuilder UseAuditLogging(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<AuditLoggingMiddleware>();
    }
}
