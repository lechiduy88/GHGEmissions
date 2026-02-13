using Xunit;
using Microsoft.AspNetCore.Mvc.Testing;
using System.Net;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.IntegrationTests;

public class ActivitiesControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;
    private string? _authToken;

    public ActivitiesControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = _factory.CreateClient();
    }

    private async Task<string> GetAuthTokenAsync()
    {
        if (_authToken != null)
            return _authToken;

        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "admin",
            Password = "Admin@123"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        var loginResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        
        _authToken = loginResponse?.Data?.Token ?? throw new Exception("Failed to get auth token");
        return _authToken;
    }

    [Fact]
    public async Task CreateActivity_ValidData_ReturnsCreated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            IsYearlyTotal = false
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(100, result.Data.Quantity);
        Assert.NotEmpty(result.Data.Unit); // Unit should be auto-filled
        Assert.True(result.Data.CO2eq > 0); // CO2eq should be calculated
    }

    [Fact]
    public async Task CreateActivity_InvalidFuelId_ReturnsBadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 9999,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetActivities_WithoutAuth_ReturnsUnauthorized()
    {
        // Act
        var response = await _client.GetAsync("/api/activities");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetActivities_WithAuth_ReturnsPagedResult()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/activities?pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<PagedResultDto<ActivityDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotNull(result.Data.Items);
    }

    [Fact]
    public async Task GetActivities_WithFilters_ReturnsFilteredResults()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/activities?scope=1&pageNumber=1&pageSize=10");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<PagedResultDto<ActivityDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        
        // All returned activities should be from Scope 1
        foreach (var activity in result.Data.Items)
        {
            Assert.Equal("1", activity.Scope);
        }
    }

    [Fact]
    public async Task GetActivity_ExistingId_ReturnsActivity()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // First create an activity
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 50,
            EquipmentName = "Test Equipment for Get",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/activities", createDto);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        var activityId = createResult?.Data?.ActivityId ?? 0;

        // Act
        var response = await _client.GetAsync($"/api/activities/{activityId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(activityId, result.Data.ActivityId);
    }

    [Fact]
    public async Task GetActivity_NonExistingId_ReturnsNotFound()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/activities/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task UpdateActivity_ValidData_ReturnsUpdated()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // First create an activity
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Original Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/activities", createDto);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        var activityId = createResult?.Data?.ActivityId ?? 0;

        // Update the activity
        var updateDto = new UpdateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 150,
            EquipmentName = "Updated Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/activities/{activityId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(150, result.Data.Quantity);
        Assert.Equal("Updated Equipment", result.Data.EquipmentName);
    }

    [Fact]
    public async Task DeleteActivity_ValidActivity_ReturnsSuccess()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // First create an activity
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Equipment to Delete",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/activities", createDto);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        var activityId = createResult?.Data?.ActivityId ?? 0;

        // Act
        var response = await _client.DeleteAsync($"/api/activities/{activityId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.True(result.Success);

        // Verify activity is deleted
        var getResponse = await _client.GetAsync($"/api/activities/{activityId}");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task GetActivitySummary_ReturnsAggregatedData()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Act
        var response = await _client.GetAsync("/api/activities/summary");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivitySummaryResponseDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.NotNull(result.Data.ByScope);
        Assert.NotNull(result.Data.ByCategory);
    }

    [Fact]
    public async Task AutoFillUnit_WhenCreatingActivity_UsesUnitFromFuel()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Get a fuel to know its unit
        var fuelsResponse = await _client.GetAsync("/api/fuels");
        var fuelsResult = await fuelsResponse.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<FuelDto>>>();
        var fuel = fuelsResult?.Data?.FirstOrDefault();
        
        Assert.NotNull(fuel);

        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = fuel.FuelId,
            Quantity = 100,
            EquipmentName = "Test Auto-Fill Unit",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities", createDto);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal(fuel.Unit, result.Data.Unit); // Unit should match fuel's unit
    }

    [Fact]
    public async Task DeleteActivity_VerifiedActivity_ReturnsBadRequest()
    {
        // Arrange
        var token = await GetAuthTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // First create an activity
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Equipment to Verify and Try Delete",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var createResponse = await _client.PostAsJsonAsync("/api/activities", createDto);
        var createResult = await createResponse.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        var activityId = createResult?.Data?.ActivityId ?? 0;

        // Verify the activity
        var verifyDto = new VerifyActivityDto
        {
            Notes = "Verified for deletion test"
        };

        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Act - Try to delete the verified activity
        var response = await _client.DeleteAsync($"/api/activities/{activityId}");

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<object>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không thể xóa hoạt động đã kiểm định", result.Message);
    }
}
