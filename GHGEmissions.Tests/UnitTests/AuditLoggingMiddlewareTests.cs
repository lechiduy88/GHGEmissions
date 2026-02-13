using System.Security.Claims;
using System.Text;
using GHGEmissions.API.Middleware;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class AuditLoggingMiddlewareTests
{
    private readonly Mock<IAuditLogRepository> _mockAuditLogRepository;
    private readonly Mock<ILogger<AuditLoggingMiddleware>> _mockLogger;
    private readonly Mock<RequestDelegate> _mockNext;

    public AuditLoggingMiddlewareTests()
    {
        _mockAuditLogRepository = new Mock<IAuditLogRepository>();
        _mockLogger = new Mock<ILogger<AuditLoggingMiddleware>>();
        _mockNext = new Mock<RequestDelegate>();
    }

    [Fact]
    public async Task InvokeAsync_ShouldSkipNonApiPaths()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/health", HttpMethods.Get);

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        _mockNext.Verify(next => next(context), Times.Once);
        _mockAuditLogRepository.Verify(repo => repo.AddAsync(It.IsAny<AuditLog>(), default), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_ShouldSkipGetRequests()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities", HttpMethods.Get);

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        _mockNext.Verify(next => next(context), Times.Once);
        _mockAuditLogRepository.Verify(repo => repo.AddAsync(It.IsAny<AuditLog>(), default), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_ShouldLogPostRequest()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities", HttpMethods.Post, userId: 1);
        
        var requestBody = "{\"fuelId\":1,\"quantity\":100}";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBody));
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 201;
            var responseBody = "{\"activityId\":123}";
            context.Response.Body.Write(Encoding.UTF8.GetBytes(responseBody));
        });

        AuditLog? capturedLog = null;
        _mockAuditLogRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), default))
            .Callback<AuditLog, CancellationToken>((log, _) => capturedLog = log)
            .ReturnsAsync((AuditLog log, CancellationToken _) => log);

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        _mockAuditLogRepository.Verify(repo => repo.AddAsync(It.IsAny<AuditLog>(), default), Times.Once);
        
        Assert.NotNull(capturedLog);
        Assert.Equal(1, capturedLog.UserId);
        Assert.Equal("CREATE", capturedLog.Action);
        Assert.Equal("activities", capturedLog.TableAffected);
    }

    [Fact]
    public async Task InvokeAsync_ShouldLogPutRequest()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities/123", HttpMethods.Put, userId: 1);
        
        var requestBody = "{\"quantity\":200}";
        context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(requestBody));
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 200;
        });

        AuditLog? capturedLog = null;
        _mockAuditLogRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), default))
            .Callback<AuditLog, CancellationToken>((log, _) => capturedLog = log)
            .ReturnsAsync((AuditLog log, CancellationToken _) => log);

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        Assert.NotNull(capturedLog);
        Assert.Equal("UPDATE", capturedLog.Action);
        Assert.Equal("activities", capturedLog.TableAffected);
        Assert.Equal(123, capturedLog.RecordId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldLogDeleteRequest()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities/456", HttpMethods.Delete, userId: 1);
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 204;
        });

        AuditLog? capturedLog = null;
        _mockAuditLogRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), default))
            .Callback<AuditLog, CancellationToken>((log, _) => capturedLog = log)
            .ReturnsAsync((AuditLog log, CancellationToken _) => log);

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        Assert.NotNull(capturedLog);
        Assert.Equal("DELETE", capturedLog.Action);
        Assert.Equal("activities", capturedLog.TableAffected);
        Assert.Equal(456, capturedLog.RecordId);
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotLogWhenUserNotAuthenticated()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities", HttpMethods.Post, userId: null);
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 201;
        });

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        _mockAuditLogRepository.Verify(repo => repo.AddAsync(It.IsAny<AuditLog>(), default), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_ShouldNotLogWhenRequestFails()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities", HttpMethods.Post, userId: 1);
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 400; // Bad Request
        });

        // Act
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);

        // Assert
        _mockAuditLogRepository.Verify(repo => repo.AddAsync(It.IsAny<AuditLog>(), default), Times.Never);
    }

    [Fact]
    public async Task InvokeAsync_ShouldHandleRepositoryException()
    {
        // Arrange
        var middleware = new AuditLoggingMiddleware(_mockNext.Object, _mockLogger.Object);
        var context = CreateHttpContext("/api/activities", HttpMethods.Post, userId: 1);
        
        _mockNext.Setup(next => next(context)).Callback(() =>
        {
            context.Response.StatusCode = 201;
        });

        _mockAuditLogRepository
            .Setup(repo => repo.AddAsync(It.IsAny<AuditLog>(), default))
            .ThrowsAsync(new Exception("Database error"));

        // Act & Assert - should not throw
        await middleware.InvokeAsync(context, _mockAuditLogRepository.Object);
        
        // Verify error was logged
        _mockLogger.Verify(
            x => x.Log(
                LogLevel.Error,
                It.IsAny<EventId>(),
                It.Is<It.IsAnyType>((v, t) => true),
                It.IsAny<Exception>(),
                It.Is<Func<It.IsAnyType, Exception?, string>>((v, t) => true)),
            Times.Once);
    }

    private DefaultHttpContext CreateHttpContext(string path, string method, int? userId = null)
    {
        var context = new DefaultHttpContext();
        context.Request.Path = path;
        context.Request.Method = method;
        context.Response.Body = new MemoryStream();

        if (userId.HasValue)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId.Value.ToString())
            };
            var identity = new ClaimsIdentity(claims, "TestAuth");
            context.User = new ClaimsPrincipal(identity);
        }

        return context;
    }
}
