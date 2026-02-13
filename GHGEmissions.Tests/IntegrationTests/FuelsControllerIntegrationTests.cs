using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.IntegrationTests;

public class FuelsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public FuelsControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    #region GetFuels Tests

    [Fact]
    public async Task GetFuels_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/fuels");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetFuels_ReturnsAllFuels_WhenAuthenticated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/fuels");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<FuelDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.Equal("Lấy danh sách nhiên liệu thành công", result.Message);
    }

    [Fact]
    public async Task GetFuels_ReturnsOnlyActiveFuels_WhenActiveOnlyIsTrue()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/fuels?activeOnly=true");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<FuelDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        
        // Verify all fuels are active
        var fuels = result.Data.ToList();
        Assert.All(fuels, f => Assert.True(f.IsActive));
    }

    #endregion

    #region GetFuel Tests

    [Fact]
    public async Task GetFuel_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/fuels/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/fuels/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<FuelDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", result.Message);
    }

    #endregion

    #region CreateFuel Tests

    [Fact]
    public async Task CreateFuel_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var createDto = new CreateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "lít",
            EmissionFactor = 2.5m,
            SourceReference = "Test Reference"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CreateFuel_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("DataEntry"); // Non-admin role
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "lít",
            EmissionFactor = 2.5m,
            SourceReference = "Test Reference"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task CreateFuel_ReturnsBadRequest_WhenEmissionFactorIsZero()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateFuelDto
        {
            FuelName = "Invalid Fuel",
            Unit = "lít",
            EmissionFactor = 0m, // Invalid: must be positive
            SourceReference = "Test Reference"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    #endregion

    #region UpdateFuel Tests

    [Fact]
    public async Task UpdateFuel_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        var updateDto = new UpdateFuelDto
        {
            FuelName = "Updated Fuel",
            Unit = "lít",
            EmissionFactor = 2.8m
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/fuels/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task UpdateFuel_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("DataEntry");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateFuelDto
        {
            FuelName = "Updated Fuel",
            Unit = "lít",
            EmissionFactor = 2.8m
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/fuels/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task UpdateFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateFuelDto
        {
            FuelName = "Updated Fuel",
            Unit = "lít",
            EmissionFactor = 2.8m
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/fuels/99999", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region DeleteFuel Tests

    [Fact]
    public async Task DeleteFuel_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.DeleteAsync("/api/fuels/1");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task DeleteFuel_ReturnsForbidden_WhenUserIsNotAdmin()
    {
        // Arrange
        var token = await GetAuthTokenAsync("DataEntry");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/fuels/1");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task DeleteFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.DeleteAsync("/api/fuels/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    #endregion

    #region GetEmissionFactorHistory Tests

    [Fact]
    public async Task GetEmissionFactorHistory_ReturnsUnauthorized_WhenNoToken()
    {
        // Act
        var response = await _client.GetAsync("/api/fuels/1/emission-factors");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetEmissionFactorHistory_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/fuels/99999/emission-factors");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<FuelDto>>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", result.Message);
    }

    #endregion

    #region Helper Methods

    private async Task<string> GetAuthTokenAsync(string role = "Admin")
    {
        // Register a test user
        var registerDto = new RegisterRequestDto
        {
            UserName = $"testuser_{Guid.NewGuid():N}",
            Email = $"test_{Guid.NewGuid():N}@example.com",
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

        // After registration, login to get token
        var loginAfterRegisterDto = new LoginRequestDto
        {
            UserNameOrEmail = registerDto.UserName,
            Password = registerDto.Password
        };

        var loginAfterRegisterResponse = await _client.PostAsJsonAsync("/api/auth/login", loginAfterRegisterDto);
        var loginAfterRegisterResult = await loginAfterRegisterResponse.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return loginAfterRegisterResult?.Data?.Token ?? string.Empty;
    }

    #endregion
}
