using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.IntegrationTests;

public class VerificationsControllerIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly HttpClient _client;

    public VerificationsControllerIntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    private async Task<string> GetVerifierTokenAsync()
    {
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "verifier@test.com",
            Password = "Verifier123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // Register the verifier if not exists
            var registerRequest = new RegisterRequestDto
            {
                Email = "verifier@test.com",
                Password = "Verifier123!",
                FullName = "Test Verifier",
                Role = "Kiểm định viên"
            };

            await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
            response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        }

        var loginResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return loginResponse?.Data?.Token ?? string.Empty;
    }

    private async Task<string> GetDataEntryTokenAsync()
    {
        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "dataentry@test.com",
            Password = "DataEntry123!"
        };

        var response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        
        if (!response.IsSuccessStatusCode)
        {
            // Register the data entry user if not exists
            var registerRequest = new RegisterRequestDto
            {
                Email = "dataentry@test.com",
                Password = "DataEntry123!",
                FullName = "Test Data Entry",
                Role = "Nhập liệu viên"
            };

            await _client.PostAsJsonAsync("/api/auth/register", registerRequest);
            response = await _client.PostAsJsonAsync("/api/auth/login", loginRequest);
        }

        var loginResponse = await response.Content.ReadFromJsonAsync<ApiResponseDto<LoginResponseDto>>();
        return loginResponse?.Data?.Token ?? string.Empty;
    }

    private async Task<int> CreateTestActivityAsync(string token)
    {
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

        var response = await _client.PostAsJsonAsync("/api/activities", createDto);
        
        // Check if response is successful before deserializing
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new Exception($"Failed to create test activity. Status: {response.StatusCode}, Content: {errorContent}");
        }
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        
        return result?.Data?.ActivityId ?? 0;
    }

    [Fact]
    public async Task VerifyActivity_WithVerifierRole_ReturnsSuccess()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto
        {
            Notes = "Dữ liệu đã được kiểm tra và xác nhận chính xác"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("verified", result.Data.Status);
        Assert.Equal(activityId, result.Data.ActivityId);
        Assert.Equal(verifyDto.Notes, result.Data.Notes);
    }

    [Fact]
    public async Task VerifyActivity_WithoutVerifierRole_ReturnsUnauthorized()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        // Try to verify with data entry role (should fail)
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dataEntryToken);

        var verifyDto = new VerifyActivityDto
        {
            Notes = "Attempting to verify without proper role"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task VerifyActivity_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;

        var verifyDto = new VerifyActivityDto
        {
            Notes = "Attempting to verify without authentication"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities/1/verify", verifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task VerifyActivity_NonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto
        {
            Notes = "Verifying non-existent activity"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities/99999/verify", verifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy hoạt động", result.Message);
    }

    [Fact]
    public async Task VerifyActivity_AlreadyVerified_ReturnsBadRequest()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto
        {
            Notes = "First verification"
        };

        // First verification
        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Try to verify again
        var secondVerifyDto = new VerifyActivityDto
        {
            Notes = "Second verification attempt"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", secondVerifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Hoạt động đã được kiểm định", result.Message);
    }

    [Fact]
    public async Task VerifyActivity_WithoutNotes_ReturnsSuccess()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto(); // No notes

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("verified", result.Data.Status);
        Assert.Null(result.Data.Notes);
    }

    [Fact]
    public async Task VerifyActivity_PreventsEditingVerifiedActivity()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        // Verify the activity
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto
        {
            Notes = "Verified"
        };

        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Try to edit the verified activity
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dataEntryToken);

        var updateDto = new UpdateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 200, // Changed quantity
            EquipmentName = "Updated Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            IsYearlyTotal = false
        };

        // Act
        var response = await _client.PutAsJsonAsync($"/api/activities/{activityId}", updateDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<ActivityDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không thể chỉnh sửa hoạt động đã kiểm định", result.Message);
    }

    [Fact]
    public async Task RejectActivity_WithVerifierRole_ReturnsSuccess()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var rejectDto = new RejectActivityDto
        {
            Reason = "Dữ liệu không chính xác, thiếu chứng từ đính kèm"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("rejected", result.Data.Status);
        Assert.Equal(activityId, result.Data.ActivityId);
        Assert.Equal(rejectDto.Reason, result.Data.Notes);
    }

    [Fact]
    public async Task RejectActivity_WithoutVerifierRole_ReturnsUnauthorized()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        // Try to reject with data entry role (should fail)
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dataEntryToken);

        var rejectDto = new RejectActivityDto
        {
            Reason = "Attempting to reject without proper role"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task RejectActivity_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;

        var rejectDto = new RejectActivityDto
        {
            Reason = "Attempting to reject without authentication"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities/1/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task RejectActivity_NonExistentActivity_ReturnsNotFound()
    {
        // Arrange
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var rejectDto = new RejectActivityDto
        {
            Reason = "Rejecting non-existent activity"
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/activities/99999/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Không tìm thấy hoạt động", result.Message);
    }

    [Fact]
    public async Task RejectActivity_AlreadyVerified_ReturnsBadRequest()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        // First verify the activity
        var verifyDto = new VerifyActivityDto
        {
            Notes = "Verified"
        };
        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Try to reject verified activity
        var rejectDto = new RejectActivityDto
        {
            Reason = "Trying to reject verified activity"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.False(result.Success);
        Assert.Contains("Hoạt động đã được kiểm định", result.Message);
    }

    [Fact]
    public async Task RejectActivity_WithoutReason_ReturnsBadRequest()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var rejectDto = new RejectActivityDto
        {
            Reason = "" // Empty reason
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RejectActivity_WithShortReason_ReturnsBadRequest()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var rejectDto = new RejectActivityDto
        {
            Reason = "Short" // Less than 10 characters
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", rejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task RejectActivity_CanRejectPreviouslyRejectedActivity()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        // First rejection
        var firstRejectDto = new RejectActivityDto
        {
            Reason = "Thiếu chứng từ đính kèm"
        };
        await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", firstRejectDto);

        // Second rejection (should succeed)
        var secondRejectDto = new RejectActivityDto
        {
            Reason = "Vẫn còn thiếu chứng từ sau khi cập nhật"
        };

        // Act
        var response = await _client.PostAsJsonAsync($"/api/activities/{activityId}/reject", secondRejectDto);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<VerificationDto>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.Equal("rejected", result.Data.Status);
        Assert.Equal(secondRejectDto.Reason, result.Data.Notes);
    }

    [Fact]
    public async Task GetVerifications_WithVerifierRole_ReturnsSuccess()
    {
        // Arrange
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        // Act
        var response = await _client.GetAsync("/api/verifications");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<VerificationDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
    }

    [Fact]
    public async Task GetVerifications_WithoutVerifierRole_ReturnsForbidden()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", dataEntryToken);

        // Act
        var response = await _client.GetAsync("/api/verifications");

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetVerifications_WithoutAuthentication_ReturnsUnauthorized()
    {
        // Arrange
        _client.DefaultRequestHeaders.Authorization = null;

        // Act
        var response = await _client.GetAsync("/api/verifications");

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetVerifications_WithStatusFilter_ReturnsFilteredResults()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId1 = await CreateTestActivityAsync(dataEntryToken);
        var activityId2 = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        // Verify one activity
        await _client.PostAsJsonAsync($"/api/activities/{activityId1}/verify", new VerifyActivityDto { Notes = "Verified" });
        
        // Reject another activity
        await _client.PostAsJsonAsync($"/api/activities/{activityId2}/reject", new RejectActivityDto { Reason = "Rejected for testing" });

        // Act - Get only verified
        var response = await _client.GetAsync("/api/verifications?status=verified");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<VerificationDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.All(result.Data, v => Assert.Equal("verified", v.Status));
    }

    [Fact]
    public async Task GetVerifications_WithActivityIdFilter_ReturnsFilteredResults()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        // Verify the activity
        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", new VerifyActivityDto { Notes = "Verified" });

        // Act
        var response = await _client.GetAsync($"/api/verifications?activityId={activityId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<VerificationDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        Assert.All(result.Data, v => Assert.Equal(activityId, v.ActivityId));
    }

    [Fact]
    public async Task GetVerifications_ReturnsVerificationDetails()
    {
        // Arrange
        var dataEntryToken = await GetDataEntryTokenAsync();
        var activityId = await CreateTestActivityAsync(dataEntryToken);
        
        var verifierToken = await GetVerifierTokenAsync();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", verifierToken);

        var verifyDto = new VerifyActivityDto { Notes = "Test verification notes" };
        await _client.PostAsJsonAsync($"/api/activities/{activityId}/verify", verifyDto);

        // Act
        var response = await _client.GetAsync($"/api/verifications?activityId={activityId}");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        
        var result = await response.Content.ReadFromJsonAsync<ApiResponseDto<IEnumerable<VerificationDto>>>();
        Assert.NotNull(result);
        Assert.True(result.Success);
        Assert.NotNull(result.Data);
        
        var verification = result.Data.First();
        Assert.Equal(activityId, verification.ActivityId);
        Assert.Equal("verified", verification.Status);
        Assert.Equal(verifyDto.Notes, verification.Notes);
        Assert.NotEmpty(verification.VerifierName);
        Assert.True(verification.VerificationDate <= DateTime.UtcNow);
    }
}

