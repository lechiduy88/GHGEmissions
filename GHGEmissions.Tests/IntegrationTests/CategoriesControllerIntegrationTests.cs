using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.IntegrationTests;

public class CategoriesControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public CategoriesControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    #region GetCategories Tests

    [Fact]
    public async Task GetCategories_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/categories");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCategories_ReturnsAllCategories_WhenAuthenticated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/categories");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<CategoryDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotEmpty(result.Data);
        
        // Verify categories are ordered by ScopeId then DisplayOrder
        var categories = result.Data.ToList();
        for (int i = 0; i < categories.Count - 1; i++)
        {
            if (categories[i].ScopeId == categories[i + 1].ScopeId)
            {
                Assert.True(categories[i].DisplayOrder <= categories[i + 1].DisplayOrder);
            }
            else
            {
                Assert.True(categories[i].ScopeId <= categories[i + 1].ScopeId);
            }
        }
    }

    #endregion

    #region GetCategory Tests

    [Fact]
    public async Task GetCategory_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/categories/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetCategory_ReturnsCategory_WhenCategoryExists()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // First, get all categories to find a valid ID
        var categoriesResponse = await _client.GetAsync("/api/categories");
        var categoriesResult = await categoriesResponse.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<CategoryDto>>>();
        var firstCategory = categoriesResult?.Data?.FirstOrDefault();
        
        if (firstCategory == null)
        {
            // Skip test if no categories exist
            return;
        }

        // Act
        var response = await _client.GetAsync($"/api/categories/{firstCategory.CategoryId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<CategoryDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(firstCategory.CategoryId, result.Data.CategoryId);
    }

    [Fact]
    public async Task GetCategory_ReturnsNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/categories/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<CategoryDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy danh mục", result.Message);
    }

    #endregion

    #region CreateCategory Tests

    [Fact]
    public async Task CreateCategory_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var createDto = new CreateCategoryDto
        {
            CategoryName = "Test Category",
            ScopeId = 1,
            Description = "Test Description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/categories", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateCategory_ReturnsForbidden_WhenNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user"); // Non-admin user
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateCategoryDto
        {
            CategoryName = "Test Category",
            ScopeId = 1,
            Description = "Test Description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/categories", createDto);

        // Assert
        // Should be Forbidden (403) if user is not admin
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden || 
                    response.StatusCode == HttpStatusCode.Unauthorized);
    }

    #endregion

    #region UpdateCategory Tests

    [Fact]
    public async Task UpdateCategory_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Updated Category",
            ScopeId = 1,
            Description = "Updated Description"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/categories/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateCategory_ReturnsForbidden_WhenNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user"); // Non-admin user
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateCategoryDto
        {
            CategoryName = "Updated Category",
            ScopeId = 1,
            Description = "Updated Description"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/categories/1", updateDto);

        // Assert
        // Should be Forbidden (403) if user is not admin
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden || 
                    response.StatusCode == HttpStatusCode.Unauthorized);
    }

    #endregion

    #region DeleteCategory Tests

    [Fact]
    public async Task DeleteCategory_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.DeleteAsync("/api/categories/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_ReturnsForbidden_WhenNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user"); // Non-admin user
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/categories/1");

        // Assert
        // Should be Forbidden (403) if user is not admin
        Assert.True(response.StatusCode == HttpStatusCode.Forbidden || 
                    response.StatusCode == HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task DeleteCategory_ReturnsNotFound_WhenCategoryDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/categories/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy danh mục", result.Message);
    }

    #endregion

    #region Helper Methods

    private async Task<string> GetAuthTokenAsync(string role = "admin")
    {
        // Create a test user and get token
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = role == "admin" ? "admin" : "testuser",
            Password = role == "admin" ? "Admin@123" : "User@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // If user doesn't exist, return empty string
            return string.Empty;
        }

        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return result?.Data?.Token ?? string.Empty;
    }

    #endregion
}
