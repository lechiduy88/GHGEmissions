using System.Net;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace GHGEmissions.Tests.IntegrationTests;

public class GlobalExceptionHandlingIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public GlobalExceptionHandlingIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task MiddlewareIsRegistered_ApplicationStarts()
    {
        // Arrange & Act
        var response = await _client.GetAsync("/api/scopes");

        // Assert - The application should start successfully with the middleware registered
        // We expect either success or unauthorized, but not a server error
        Assert.True(
            response.StatusCode == HttpStatusCode.OK || 
            response.StatusCode == HttpStatusCode.Unauthorized
        );
    }

    [Fact]
    public async Task ProtectedEndpoint_WithoutAuth_ReturnsUnauthorized()
    {
        // Arrange - Try to access a protected endpoint without authentication

        // Act
        var response = await _client.GetAsync("/api/fuels");

        // Assert - Should return 401 Unauthorized (authentication middleware runs before exception handling)
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task NonExistentEndpoint_ReturnsNotFound()
    {
        // Arrange
        var nonExistentPath = "/api/nonexistent/endpoint";

        // Act
        var response = await _client.GetAsync(nonExistentPath);

        // Assert - Should return 404 Not Found
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task ApplicationHandlesRequests_WithMiddlewareInPipeline()
    {
        // Arrange - Make multiple requests to verify middleware doesn't break the pipeline

        // Act
        var response1 = await _client.GetAsync("/api/scopes");
        var response2 = await _client.GetAsync("/api/fuels");
        var response3 = await _client.GetAsync("/api/categories");

        // Assert - All requests should be processed (not throw unhandled exceptions)
        Assert.NotEqual(HttpStatusCode.InternalServerError, response1.StatusCode);
        Assert.NotEqual(HttpStatusCode.InternalServerError, response2.StatusCode);
        Assert.NotEqual(HttpStatusCode.InternalServerError, response3.StatusCode);
    }
}
