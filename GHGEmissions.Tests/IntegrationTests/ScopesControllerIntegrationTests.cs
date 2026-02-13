using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.IntegrationTests;

public class ScopesControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public ScopesControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetScopes_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/scopes");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetScopes_ReturnsScopes_WhenAuthenticated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/scopes");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<ScopeDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotEmpty(result.Data);
        
        // Verify we have 3 scopes
        var scopes = result.Data.ToList();
        Assert.Equal(3, scopes.Count);
        
        // Verify ordering
        Assert.Equal(1, scopes[0].DisplayOrder);
        Assert.Equal(2, scopes[1].DisplayOrder);
        Assert.Equal(3, scopes[2].DisplayOrder);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/scopes/1/categories");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsCategories_WhenScopeExists()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act - Get categories for Scope 1
        var response = await _client.GetAsync("/api/scopes/1/categories");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<CategoryDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotEmpty(result.Data);
        
        // Verify categories belong to Scope 1
        var categories = result.Data.ToList();
        Assert.All(categories, c => Assert.Equal(1, c.ScopeId));
        
        // Verify all categories are active
        Assert.All(categories, c => Assert.True(c.IsActive));
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsNotFound_WhenScopeDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/scopes/999/categories");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<CategoryDto>>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy phạm vi", result.Message);
    }

    [Fact]
    public async Task GetCategoriesByScope_ReturnsOrderedCategories()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/scopes/1/categories");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<CategoryDto>>>();
        Assert.NotNull(result);
        
        var categories = result.Data.ToList();
        
        // Verify categories are ordered by DisplayOrder
        for (int i = 0; i < categories.Count - 1; i++)
        {
            Assert.True(categories[i].DisplayOrder <= categories[i + 1].DisplayOrder);
        }
    }

    private async Task<string> GetAuthTokenAsync()
    {
        // Create a test user and get token
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "admin",
            Password = "Admin@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // If admin doesn't exist, this is expected in a fresh test database
            // Return empty string and let the test handle unauthorized
            return string.Empty;
        }

        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return result?.Data?.Token ?? string.Empty;
    }
}
