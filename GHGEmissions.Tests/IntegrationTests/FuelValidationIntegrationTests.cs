using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.IntegrationTests;

public class FuelValidationIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public FuelValidationIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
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
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = 0, // Invalid: must be positive
            SourceReference = "Test"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<FuelDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Hệ số phát thải phải là số dương", result.Errors);
    }

    [Fact]
    public async Task CreateFuel_ReturnsBadRequest_WhenEmissionFactorIsNegative()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = -1.5m, // Invalid: must be positive
            SourceReference = "Test"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<FuelDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Hệ số phát thải phải là số dương", result.Errors);
    }

    [Fact]
    public async Task UpdateFuel_ReturnsBadRequest_WhenEmissionFactorIsZero()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var updateDto = new UpdateFuelDto
        {
            FuelName = "Updated Fuel",
            Unit = "kg",
            EmissionFactor = 0, // Invalid: must be positive
            SourceReference = "Test"
        };

        // Act
        var response = await _client.PutAsJsonAsync("/api/fuels/1", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<FuelDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Hệ số phát thải phải là số dương", result.Errors);
    }

    [Fact]
    public async Task CreateFuel_ReturnsSuccess_WhenEmissionFactorIsPositive()
    {
        // Arrange
        var token = await GetAuthTokenAsync("Admin");
        _client.DefaultRequestHeaders.Authorization = 
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateFuelDto
        {
            FuelName = $"Valid Fuel {Guid.NewGuid()}",
            Unit = "kg",
            EmissionFactor = 2.68m, // Valid: positive number
            SourceReference = "IPCC 2006"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/fuels", createDto);

        // Assert
        Assert.True(
            response.StatusCode == HttpStatusCode.Created || 
            response.StatusCode == HttpStatusCode.OK,
            $"Expected Created or OK, but got {response.StatusCode}"
        );
    }

    private async Task<string> GetAuthTokenAsync(string role = "Admin")
    {
        // This is a simplified version - in real tests, you'd authenticate properly
        // For now, we'll use a mock token or skip auth in test environment
        var loginDto = new LoginRequestDto
        {
            UserNameOrEmail = role == "Admin" ? "admin@test.com" : "user@test.com",
            Password = "Test@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginDto);
        
        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
            return result?.Data?.Token ?? string.Empty;
        }

        return string.Empty;
    }
}
