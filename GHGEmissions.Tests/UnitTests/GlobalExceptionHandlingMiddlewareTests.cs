using System.Net;
using System.Text.Json;
using GHGEmissions.API.Middleware;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class GlobalExceptionHandlingMiddlewareTests
{
    private readonly Mock<ILogger<GlobalExceptionHandlingMiddleware>> _mockLogger;
    private readonly DefaultHttpContext _httpContext;

    public GlobalExceptionHandlingMiddlewareTests()
    {
        _mockLogger = new Mock<ILogger<GlobalExceptionHandlingMiddleware>>();
        _httpContext = new DefaultHttpContext();
        _httpContext.Response.Body = new MemoryStream();
    }

    [Fact]
    public async Task InvokeAsync_NoException_CallsNextMiddleware()
    {
        // Arrange
        var nextCalled = false;
        RequestDelegate next = (HttpContext ctx) =>
        {
            nextCalled = true;
            return Task.CompletedTask;
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.True(nextCalled);
    }

    [Fact]
    public async Task InvokeAsync_ArgumentNullException_ReturnsBadRequest()
    {
        // Arrange
        var exceptionMessage = "Value cannot be null. (Parameter 'testParam')";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new ArgumentNullException("testParam");
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.BadRequest, _httpContext.Response.StatusCode);
        Assert.Equal("application/json", _httpContext.Response.ContentType);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(400, problemDetails.Status);
        Assert.Equal("Bad Request", problemDetails.Title);
        Assert.Contains("testParam", problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_ArgumentException_ReturnsBadRequest()
    {
        // Arrange
        var exceptionMessage = "Invalid argument provided";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new ArgumentException(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.BadRequest, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(400, problemDetails.Status);
        Assert.Equal("Bad Request", problemDetails.Title);
        Assert.Equal(exceptionMessage, problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_InvalidOperationException_ReturnsBadRequest()
    {
        // Arrange
        var exceptionMessage = "Operation is not valid";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new InvalidOperationException(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.BadRequest, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(400, problemDetails.Status);
        Assert.Equal("Invalid Operation", problemDetails.Title);
        Assert.Equal(exceptionMessage, problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_KeyNotFoundException_ReturnsNotFound()
    {
        // Arrange
        var exceptionMessage = "Resource not found";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new KeyNotFoundException(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.NotFound, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(404, problemDetails.Status);
        Assert.Equal("Not Found", problemDetails.Title);
        Assert.Equal(exceptionMessage, problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_UnauthorizedAccessException_ReturnsForbidden()
    {
        // Arrange
        var exceptionMessage = "Access denied";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new UnauthorizedAccessException(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.Forbidden, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(403, problemDetails.Status);
        Assert.Equal("Forbidden", problemDetails.Title);
        Assert.Equal(exceptionMessage, problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_FileNotFoundException_ReturnsNotFound()
    {
        // Arrange
        var exceptionMessage = "File not found";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new FileNotFoundException(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.NotFound, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(404, problemDetails.Status);
        Assert.Equal("File Not Found", problemDetails.Title);
        Assert.Equal(exceptionMessage, problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_GenericException_ReturnsInternalServerError()
    {
        // Arrange
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new Exception("Unexpected error");
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        Assert.Equal((int)HttpStatusCode.InternalServerError, _httpContext.Response.StatusCode);

        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal(500, problemDetails.Status);
        Assert.Equal("Internal Server Error", problemDetails.Title);
        Assert.Equal("An unexpected error occurred. Please try again later.", problemDetails.Detail);
    }

    [Fact]
    public async Task InvokeAsync_Exception_LogsError()
    {
        // Arrange
        var exceptionMessage = "Test exception";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new Exception(exceptionMessage);
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => v.ToString()!.Contains("An unhandled exception occurred")),
                It.IsAny<Exception>(),
                It.IsAny<Func<It.IsAnyType, Exception?, string>>()),
            Times.Once);
    }

    [Fact]
    public async Task InvokeAsync_Exception_IncludesErrorCodeInResponse()
    {
        // Arrange
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new ArgumentException("Invalid argument");
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        var responseBody = await GetResponseBodyAsync();
        var jsonDocument = JsonDocument.Parse(responseBody);
        
        Assert.True(jsonDocument.RootElement.TryGetProperty("errorCode", out var errorCodeElement));
        Assert.Equal("INVALID_ARGUMENT", errorCodeElement.GetString());
    }

    [Fact]
    public async Task InvokeAsync_Exception_IncludesTimestampInResponse()
    {
        // Arrange
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new Exception("Test exception");
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        var beforeTimestamp = DateTime.UtcNow;
        await middleware.InvokeAsync(_httpContext);
        var afterTimestamp = DateTime.UtcNow;

        // Assert
        var responseBody = await GetResponseBodyAsync();
        var jsonDocument = JsonDocument.Parse(responseBody);
        
        Assert.True(jsonDocument.RootElement.TryGetProperty("timestamp", out var timestampElement));
        var timestamp = timestampElement.GetDateTime();
        Assert.True(timestamp >= beforeTimestamp && timestamp <= afterTimestamp);
    }

    [Fact]
    public async Task InvokeAsync_Exception_IncludesInstancePathInResponse()
    {
        // Arrange
        _httpContext.Request.Path = "/api/test/123";
        RequestDelegate next = (HttpContext ctx) =>
        {
            throw new Exception("Test exception");
        };

        var middleware = new GlobalExceptionHandlingMiddleware(next, _mockLogger.Object);

        // Act
        await middleware.InvokeAsync(_httpContext);

        // Assert
        var responseBody = await GetResponseBodyAsync();
        var problemDetails = JsonSerializer.Deserialize<ProblemDetails>(responseBody, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        });

        Assert.NotNull(problemDetails);
        Assert.Equal("/api/test/123", problemDetails.Instance);
    }

    private async Task<string> GetResponseBodyAsync()
    {
        _httpContext.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(_httpContext.Response.Body);
        return await reader.ReadToEndAsync();
    }
}
