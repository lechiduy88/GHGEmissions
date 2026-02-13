using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.IntegrationTests;

public class EmissionSourcesControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public EmissionSourcesControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    #region GetEmissionSources Tests

    [Fact]
    public async Task GetEmissionSources_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/emission-sources");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsAllSources_WhenAuthenticated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/emission-sources");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<EmissionSourceDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("Lấy danh sách nguồn phát thải thành công", result.Message);
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsFilteredByScope_WhenScopeProvided()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/emission-sources?scope=1");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<EmissionSourceDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        
        // Verify all sources have scope "1"
        var sources = result.Data.ToList();
        Assert.All(sources, s => Assert.Equal("1", s.Scope));
    }

    [Fact]
    public async Task GetEmissionSources_ReturnsOnlyActiveSources_WhenActiveOnlyIsTrue()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/emission-sources?activeOnly=true");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<EmissionSourceDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        
        // Verify all sources are active
        var sources = result.Data.ToList();
        Assert.All(sources, s => Assert.True(s.IsActive));
    }

    #endregion

    #region GetEmissionSource Tests

    [Fact]
    public async Task GetEmissionSource_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/emission-sources/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/emission-sources/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<EmissionSourceDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", result.Message);
    }

    #endregion

    #region CreateEmissionSource Tests

    [Fact]
    public async Task CreateEmissionSource_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Test Source",
            Scope = "1",
            CategoryId = 1,
            Description = "Test Description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/emission-sources", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmissionSource_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user"); // Non-admin user
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Test Source",
            Scope = "1",
            CategoryId = 1,
            Description = "Test Description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/emission-sources", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateEmissionSource_ReturnsCreated_WhenDataIsValidAndUserIsAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateEmissionSourceDto
        {
            SourceName = $"Test Source {Guid.NewGuid()}",
            Scope = "1",
            CategoryId = 1,
            Description = "Test Description",
            IsActive = true
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/emission-sources", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<EmissionSourceDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("Tạo nguồn phát thải thành công", result.Message);
        Assert.NotNull(result.Data);
        Assert.Equal(createDto.SourceName, result.Data.SourceName);
        Assert.Equal(createDto.Scope, result.Data.Scope);
        Assert.Equal(createDto.CategoryId, result.Data.CategoryId);
    }

    [Fact]
    public async Task CreateEmissionSource_ReturnsBadRequest_WhenCategoryDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateEmissionSourceDto
        {
            SourceName = "Test Source",
            Scope = "1",
            CategoryId = 99999, // Non-existent category
            Description = "Test Description"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/emission-sources", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<EmissionSourceDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Danh mục không tồn tại", result.Message);
    }

    #endregion

    #region UpdateEmissionSource Tests

    [Fact]
    public async Task UpdateEmissionSource_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Updated Source",
            Scope = "1",
            CategoryId = 1,
            Description = "Updated Description"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/emission-sources/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateEmissionSource_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Updated Source",
            Scope = "1",
            CategoryId = 1,
            Description = "Updated Description"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/emission-sources/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateEmissionSourceDto
        {
            SourceName = "Updated Source",
            Scope = "1",
            CategoryId = 1,
            Description = "Updated Description"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/emission-sources/99999", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<EmissionSourceDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", result.Message);
    }

    #endregion

    #region DeleteEmissionSource Tests

    [Fact]
    public async Task DeleteEmissionSource_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.DeleteAsync("/api/emission-sources/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteEmissionSource_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("user");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/emission-sources/1");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteEmissionSource_ReturnsNotFound_WhenSourceDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/emission-sources/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Không tìm thấy nguồn phát thải", result.Message);
    }

    #endregion

    #region Helper Methods

    private async Task<string> GetAuthTokenAsync(string role = "admin")
    {
        // Register a test user
        var registerDto = new RegisterRequestDto
        {
            UserName = $"testuser_{Guid.NewGuid()}",
            Email = $"test_{Guid.NewGuid()}@example.com",
            Password = "Test@123456",
            FullName = "Test User",
            Role = role
        };

        var registerResponse = await _client.PostAsJsonAsync("/api/auth/register", registerDto);
        
        if (!registerResponse.IsSuccessStatusCode)
        {
            // If registration fails, try to login with existing credentials
            var loginDto = new LoginRequestDto
            {
                UserNameOrEmail = "admin",
                Password = "Admin@123"
            };

            var loginResponse = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
            var loginResult = await loginResponse.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
            return loginResult?.Data?.Token ?? string.Empty;
        }

        // Login with the registered user
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = registerDto.UserName,
            Password = registerDto.Password
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        
        return result?.Data?.Token ?? string.Empty;
    }

    #endregion
}
