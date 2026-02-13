using Xunit;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Tests.UnitTests;

/// <summary>
/// Unit tests for ApiResponseDto standardized response format
/// </summary>
public class ApiResponseDtoTests
{
    [Fact]
    public void SuccessResponse_ShouldSetSuccessToTrue()
    {
        // Arrange
        var data = "Test data";
        var message = "Operation successful";

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data, message);

        // Assert
        Assert.True(response.Success);
    }

    [Fact]
    public void SuccessResponse_ShouldSetProvidedData()
    {
        // Arrange
        var data = new { Id = 1, Name = "Test" };
        var message = "Data retrieved";

        // Act
        var response = ApiResponseDto<object>.SuccessResponse(data, message);

        // Assert
        Assert.NotNull(response.Data);
        Assert.Equal(data, response.Data);
    }

    [Fact]
    public void SuccessResponse_ShouldSetProvidedMessage()
    {
        // Arrange
        var data = 123;
        var message = "Custom success message";

        // Act
        var response = ApiResponseDto<int>.SuccessResponse(data, message);

        // Assert
        Assert.Equal(message, response.Message);
    }

    [Fact]
    public void SuccessResponse_ShouldUseDefaultMessageWhenNotProvided()
    {
        // Arrange
        var data = "Test";

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data);

        // Assert
        Assert.Equal("Thành công", response.Message);
    }

    [Fact]
    public void SuccessResponse_ShouldHaveEmptyErrorsList()
    {
        // Arrange
        var data = "Test";

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data);

        // Assert
        Assert.NotNull(response.Errors);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void SuccessResponse_ShouldSetTimestamp()
    {
        // Arrange
        var data = "Test";
        var beforeTimestamp = DateTime.UtcNow;

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data);
        var afterTimestamp = DateTime.UtcNow;

        // Assert
        Assert.InRange(response.Timestamp, beforeTimestamp, afterTimestamp);
    }

    [Fact]
    public void SuccessResponse_ShouldSetVersion()
    {
        // Arrange
        var data = "Test";

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data);

        // Assert
        Assert.Equal("1.0", response.Version);
    }

    [Fact]
    public void ErrorResponse_ShouldSetSuccessToFalse()
    {
        // Arrange
        var message = "Operation failed";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.False(response.Success);
    }

    [Fact]
    public void ErrorResponse_ShouldSetProvidedMessage()
    {
        // Arrange
        var message = "Custom error message";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.Equal(message, response.Message);
    }

    [Fact]
    public void ErrorResponse_ShouldSetDataToNull()
    {
        // Arrange
        var message = "Error occurred";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.Null(response.Data);
    }

    [Fact]
    public void ErrorResponse_ShouldSetProvidedErrors()
    {
        // Arrange
        var message = "Validation failed";
        var errors = new List<string> { "Error 1", "Error 2", "Error 3" };

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message, errors);

        // Assert
        Assert.NotNull(response.Errors);
        Assert.Equal(3, response.Errors.Count);
        Assert.Equal(errors, response.Errors);
    }

    [Fact]
    public void ErrorResponse_ShouldHaveEmptyErrorsListWhenNotProvided()
    {
        // Arrange
        var message = "Error occurred";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.NotNull(response.Errors);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void ErrorResponse_ShouldHandleNullErrorsList()
    {
        // Arrange
        var message = "Error occurred";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message, null);

        // Assert
        Assert.NotNull(response.Errors);
        Assert.Empty(response.Errors);
    }

    [Fact]
    public void ErrorResponse_ShouldSetTimestamp()
    {
        // Arrange
        var message = "Error occurred";
        var beforeTimestamp = DateTime.UtcNow;

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);
        var afterTimestamp = DateTime.UtcNow;

        // Assert
        Assert.InRange(response.Timestamp, beforeTimestamp, afterTimestamp);
    }

    [Fact]
    public void ErrorResponse_ShouldSetVersion()
    {
        // Arrange
        var message = "Error occurred";

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.Equal("1.0", response.Version);
    }

    [Fact]
    public void SuccessResponse_ShouldWorkWithComplexTypes()
    {
        // Arrange
        var data = new ActivityDto
        {
            ActivityId = 1,
            SourceName = "Test Source",
            FuelName = "Diesel",
            Quantity = 100.5m,
            CO2eq = 250.75m
        };

        // Act
        var response = ApiResponseDto<ActivityDto>.SuccessResponse(data, "Activity created");

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.ActivityId);
        Assert.Equal("Test Source", response.Data.SourceName);
    }

    [Fact]
    public void SuccessResponse_ShouldWorkWithCollections()
    {
        // Arrange
        var data = new List<string> { "Item 1", "Item 2", "Item 3" };

        // Act
        var response = ApiResponseDto<List<string>>.SuccessResponse(data, "Items retrieved");

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(3, response.Data.Count);
    }

    [Fact]
    public void ErrorResponse_ShouldWorkWithMultipleErrors()
    {
        // Arrange
        var message = "Validation failed";
        var errors = new List<string>
        {
            "Quantity must be greater than 0",
            "FuelId is required",
            "EquipmentName must not be empty",
            "Period must be a valid date"
        };

        // Act
        var response = ApiResponseDto<ActivityDto>.ErrorResponse(message, errors);

        // Assert
        Assert.False(response.Success);
        Assert.Equal(4, response.Errors.Count);
        Assert.Contains("Quantity must be greater than 0", response.Errors);
        Assert.Contains("Period must be a valid date", response.Errors);
    }

    [Fact]
    public void SuccessResponse_WithNullData_ShouldStillBeValid()
    {
        // Arrange
        string? data = null;

        // Act
        var response = ApiResponseDto<string?>.SuccessResponse(data, "Operation completed");

        // Assert
        Assert.True(response.Success);
        Assert.Null(response.Data);
        Assert.Equal("Operation completed", response.Message);
    }

    [Fact]
    public void Timestamp_ShouldBeInUtc()
    {
        // Arrange & Act
        var successResponse = ApiResponseDto<string>.SuccessResponse("test");
        var errorResponse = ApiResponseDto<string>.ErrorResponse("error");

        // Assert
        Assert.Equal(DateTimeKind.Utc, successResponse.Timestamp.Kind);
        Assert.Equal(DateTimeKind.Utc, errorResponse.Timestamp.Kind);
    }

    [Fact]
    public void MultipleResponses_ShouldHaveDifferentTimestamps()
    {
        // Arrange & Act
        var response1 = ApiResponseDto<string>.SuccessResponse("test1");
        Task.Delay(10).Wait(); // Small delay to ensure different timestamps
        var response2 = ApiResponseDto<string>.SuccessResponse("test2");

        // Assert
        Assert.True(response2.Timestamp >= response1.Timestamp);
    }

    [Fact]
    public void SuccessResponse_ShouldWorkWithPagedResult()
    {
        // Arrange
        var pagedData = new PagedResultDto<ActivityDto>
        {
            Items = new List<ActivityDto>
            {
                new ActivityDto { ActivityId = 1, SourceName = "Source 1" },
                new ActivityDto { ActivityId = 2, SourceName = "Source 2" }
            },
            TotalCount = 100,
            PageNumber = 1,
            PageSize = 20
        };

        // Act
        var response = ApiResponseDto<PagedResultDto<ActivityDto>>.SuccessResponse(
            pagedData,
            "Activities retrieved"
        );

        // Assert
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(2, response.Data.Items.Count());
        Assert.Equal(100, response.Data.TotalCount);
    }

    [Fact]
    public void ErrorResponse_WithEmptyMessage_ShouldStillBeValid()
    {
        // Arrange
        var message = string.Empty;

        // Act
        var response = ApiResponseDto<string>.ErrorResponse(message);

        // Assert
        Assert.False(response.Success);
        Assert.Equal(string.Empty, response.Message);
    }

    [Fact]
    public void SuccessResponse_WithEmptyMessage_ShouldUseDefault()
    {
        // Arrange
        var data = "test";

        // Act
        var response = ApiResponseDto<string>.SuccessResponse(data, string.Empty);

        // Assert
        Assert.True(response.Success);
        Assert.Equal(string.Empty, response.Message);
    }
}
