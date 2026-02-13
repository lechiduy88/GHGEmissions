using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class AuditLogsControllerTests
{
    private readonly Mock<IAuditLogRepository> _mockRepository;
    private readonly Mock<ILogger<AuditLogsController>> _mockLogger;
    private readonly AuditLogsController _controller;

    public AuditLogsControllerTests()
    {
        _mockRepository = new Mock<IAuditLogRepository>();
        _mockLogger = new Mock<ILogger<AuditLogsController>>();
        _controller = new AuditLogsController(_mockRepository.Object, _mockLogger.Object);
    }

    [Fact]
    public async Task GetAuditLogs_WithNoFilters_ReturnsAllLogs()
    {
        // Arrange
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            },
            new AuditLog
            {
                LogId = 2,
                UserId = 2,
                User = new User { Id = 2, UserName = "user2" },
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(2, response.Data.TotalCount);
        Assert.Equal(2, response.Data.Items.Count());
    }

    [Fact]
    public async Task GetAuditLogs_WithUserIdFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var userId = 1;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = userId,
                User = new User { Id = userId, UserName = "user1" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByUserAsync(userId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(userId: userId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal(userId, log.UserId));
    }

    [Fact]
    public async Task GetAuditLogs_WithActionFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var action = "CREATE";
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = action,
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByActionAsync(action, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(action: action);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal(action, log.Action));
    }

    [Fact]
    public async Task GetAuditLogs_WithTableFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var tableName = "Activities";
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = tableName,
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByTableAsync(tableName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(tableName: tableName);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal(tableName, log.TableAffected));
    }

    [Fact]
    public async Task GetAuditLogs_WithTableAndRecordFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var tableName = "Activities";
        var recordId = 1;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = tableName,
                RecordId = recordId,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByRecordAsync(tableName, recordId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(tableName: tableName, recordId: recordId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data.TotalCount);
        Assert.All(response.Data.Items, log =>
        {
            Assert.Equal(tableName, log.TableAffected);
            Assert.Equal(recordId, log.RecordId);
        });
    }

    [Fact]
    public async Task GetAuditLogs_WithDateRangeFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var fromDate = DateTime.UtcNow.AddDays(-7);
        var toDate = DateTime.UtcNow;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow.AddDays(-3)
            }
        };

        _mockRepository.Setup(r => r.GetByDateRangeAsync(fromDate, toDate, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(fromDate: fromDate, toDate: toDate);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(1, response.Data.TotalCount);
    }

    [Fact]
    public async Task GetAuditLogs_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        var auditLogs = Enumerable.Range(1, 100).Select(i => new AuditLog
        {
            LogId = i,
            UserId = 1,
            User = new User { Id = 1, UserName = "user1" },
            Action = "CREATE",
            TableAffected = "Activities",
            RecordId = i,
            Timestamp = DateTime.UtcNow
        }).ToList();

        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs(page: 2, pageSize: 10);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(100, response.Data.TotalCount);
        Assert.Equal(10, response.Data.Items.Count());
        Assert.Equal(2, response.Data.PageNumber);
        Assert.Equal(10, response.Data.TotalPages);
    }

    [Fact]
    public async Task GetAuditLogs_WithInvalidPage_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.GetAuditLogs(page: 0);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Số trang phải lớn hơn 0", response.Errors);
    }

    [Fact]
    public async Task GetAuditLogs_WithInvalidPageSize_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.GetAuditLogs(pageSize: 101);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Kích thước trang phải từ 1 đến 100", response.Errors);
    }

    [Fact]
    public async Task GetAuditLogs_WithRecordIdButNoTableName_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.GetAuditLogs(recordId: 1);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Khi lọc theo recordId, phải cung cấp tableName", response.Errors);
    }

    [Fact]
    public async Task GetAuditLogs_WithException_ReturnsInternalServerError()
    {
        // Arrange
        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, statusCodeResult.StatusCode);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(statusCodeResult.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task GetAuditLogs_MapsUserNameCorrectly()
    {
        // Arrange
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "testuser" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        var firstLog = response.Data.Items.First();
        Assert.Equal("testuser", firstLog.UserName);
    }

    [Fact]
    public async Task GetAuditLogs_WithNullUser_ReturnsEmptyUserName()
    {
        // Arrange
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = null!,
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        var firstLog = response.Data.Items.First();
        Assert.Equal(string.Empty, firstLog.UserName);
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithValidActivityId_ReturnsLogs()
    {
        // Arrange
        var activityId = 1;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = activityId,
                Timestamp = DateTime.UtcNow.AddDays(-2)
            },
            new AuditLog
            {
                LogId = 2,
                UserId = 2,
                User = new User { Id = 2, UserName = "user2" },
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = activityId,
                ChangesBefore = "{\"quantity\": 100}",
                ChangesAfter = "{\"quantity\": 150}",
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(2, response.Data.Count);
        Assert.All(response.Data, log =>
        {
            Assert.Equal("Activities", log.TableAffected);
            Assert.Equal(activityId, log.RecordId);
        });
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithNoLogs_ReturnsEmptyList()
    {
        // Arrange
        var activityId = 999;
        var auditLogs = new List<AuditLog>();

        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetActivityAuditLogs_MapsAllFieldsCorrectly()
    {
        // Arrange
        var activityId = 1;
        var timestamp = DateTime.UtcNow;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "testuser" },
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = activityId,
                ChangesBefore = "{\"quantity\": 100}",
                ChangesAfter = "{\"quantity\": 150}",
                Timestamp = timestamp
            }
        };

        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        
        var log = response.Data.First();
        Assert.Equal(1, log.LogId);
        Assert.Equal(1, log.UserId);
        Assert.Equal("testuser", log.UserName);
        Assert.Equal("UPDATE", log.Action);
        Assert.Equal("Activities", log.TableAffected);
        Assert.Equal(activityId, log.RecordId);
        Assert.Equal("{\"quantity\": 100}", log.ChangesBefore);
        Assert.Equal("{\"quantity\": 150}", log.ChangesAfter);
        Assert.Equal(timestamp, log.Timestamp);
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithNullUser_ReturnsEmptyUserName()
    {
        // Arrange
        var activityId = 1;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = null!,
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = activityId,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        var log = response.Data.First();
        Assert.Equal(string.Empty, log.UserName);
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithException_ReturnsInternalServerError()
    {
        // Arrange
        var activityId = 1;
        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new Exception("Database error"));

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var statusCodeResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(500, statusCodeResult.StatusCode);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(statusCodeResult.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task GetActivityAuditLogs_OrdersByTimestampDescending()
    {
        // Arrange
        var activityId = 1;
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                LogId = 1,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = activityId,
                Timestamp = DateTime.UtcNow.AddDays(-5)
            },
            new AuditLog
            {
                LogId = 2,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = activityId,
                Timestamp = DateTime.UtcNow.AddDays(-1)
            },
            new AuditLog
            {
                LogId = 3,
                UserId = 1,
                User = new User { Id = 1, UserName = "user1" },
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = activityId,
                Timestamp = DateTime.UtcNow
            }
        };

        _mockRepository.Setup(r => r.GetByRecordAsync("Activities", activityId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(auditLogs);

        // Act
        var result = await _controller.GetActivityAuditLogs(activityId);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        Assert.True(response.Success);
        
        // Verify the logs are in the order returned by repository (descending by timestamp)
        Assert.Equal(3, response.Data.Count);
        Assert.Equal(1, response.Data[0].LogId);
        Assert.Equal(2, response.Data[1].LogId);
        Assert.Equal(3, response.Data[2].LogId);
    }
}
