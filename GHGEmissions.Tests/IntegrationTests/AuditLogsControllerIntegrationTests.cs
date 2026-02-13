using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Core.Interfaces;
using Xunit;

namespace GHGEmissions.Tests.IntegrationTests;

public class AuditLogsControllerIntegrationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;
    private readonly AuditLogsController _controller;
    private readonly User _testUser;

    public AuditLogsControllerIntegrationTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"TestAuditLogsDb_{Guid.NewGuid()}"));

        // Add logging
        services.AddLogging();

        // Configure Identity
        services.AddIdentity<User, IdentityRole<int>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        // Register repositories
        services.AddScoped<IAuditLogRepository, GHGEmissions.Infrastructure.Repositories.AuditLogRepository>();

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<ApplicationDbContext>();
        _context.Database.EnsureCreated();

        // Create test user
        _testUser = new User
        {
            UserName = "testuser",
            Email = "test@test.com",
            FullName = "Test User"
        };
        _context.Users.Add(_testUser);
        _context.SaveChanges();

        // Add some audit logs for testing
        var auditLogs = new List<AuditLog>
        {
            new AuditLog
            {
                UserId = _testUser.Id,
                Action = "CREATE",
                TableAffected = "Activities",
                RecordId = 1,
                ChangesBefore = null,
                ChangesAfter = "{\"quantity\": 100}",
                Timestamp = DateTime.UtcNow.AddDays(-5)
            },
            new AuditLog
            {
                UserId = _testUser.Id,
                Action = "UPDATE",
                TableAffected = "Activities",
                RecordId = 1,
                ChangesBefore = "{\"quantity\": 100}",
                ChangesAfter = "{\"quantity\": 150}",
                Timestamp = DateTime.UtcNow.AddDays(-3)
            },
            new AuditLog
            {
                UserId = _testUser.Id,
                Action = "DELETE",
                TableAffected = "Activities",
                RecordId = 2,
                ChangesBefore = "{\"quantity\": 200}",
                ChangesAfter = null,
                Timestamp = DateTime.UtcNow.AddDays(-1)
            },
            new AuditLog
            {
                UserId = _testUser.Id,
                Action = "VERIFY",
                TableAffected = "Verifications",
                RecordId = 1,
                ChangesBefore = null,
                ChangesAfter = "{\"status\": \"verified\"}",
                Timestamp = DateTime.UtcNow
            }
        };

        _context.AuditLogs.AddRange(auditLogs);
        _context.SaveChanges();

        // Create controller
        var repository = _serviceProvider.GetRequiredService<IAuditLogRepository>();
        var logger = _serviceProvider.GetRequiredService<ILogger<AuditLogsController>>();
        _controller = new AuditLogsController(repository, logger);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _serviceProvider.Dispose();
    }

    [Fact]
    public async Task GetAuditLogs_ReturnsAllLogs()
    {
        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(4, response.Data.TotalCount);
        Assert.Equal(4, response.Data.Items.Count());
    }

    [Fact]
    public async Task GetAuditLogs_WithActionFilter_ReturnsFilteredLogs()
    {
        // Act
        var result = await _controller.GetAuditLogs(action: "CREATE");

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal("CREATE", log.Action));
    }

    [Fact]
    public async Task GetAuditLogs_WithTableFilter_ReturnsFilteredLogs()
    {
        // Act
        var result = await _controller.GetAuditLogs(tableName: "Activities");

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(3, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal("Activities", log.TableAffected));
    }

    [Fact]
    public async Task GetAuditLogs_WithTableAndRecordFilter_ReturnsFilteredLogs()
    {
        // Act
        var result = await _controller.GetAuditLogs(tableName: "Activities", recordId: 1);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(2, response.Data.TotalCount);
        Assert.All(response.Data.Items, log =>
        {
            Assert.Equal("Activities", log.TableAffected);
            Assert.Equal(1, log.RecordId);
        });
    }

    [Fact]
    public async Task GetAuditLogs_WithDateRangeFilter_ReturnsFilteredLogs()
    {
        // Arrange
        var fromDate = DateTime.UtcNow.AddDays(-4);
        var toDate = DateTime.UtcNow.AddDays(-2);

        // Act
        var result = await _controller.GetAuditLogs(fromDate: fromDate, toDate: toDate);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.TotalCount);
    }

    [Fact]
    public async Task GetAuditLogs_WithPagination_ReturnsCorrectPage()
    {
        // Act
        var result = await _controller.GetAuditLogs(page: 1, pageSize: 2);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.PageNumber);
        Assert.Equal(2, response.Data.PageSize);
        Assert.Equal(2, response.Data.Items.Count());
    }

    [Fact]
    public async Task GetAuditLogs_WithInvalidPage_ReturnsBadRequest()
    {
        // Act
        var result = await _controller.GetAuditLogs(page: 0);

        // Assert
        var badRequestResult = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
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
        var badRequestResult = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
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
        var badRequestResult = Assert.IsType<Microsoft.AspNetCore.Mvc.BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Contains("Khi lọc theo recordId, phải cung cấp tableName", response.Errors);
    }

    [Fact]
    public async Task GetAuditLogs_IncludesUserName()
    {
        // Act
        var result = await _controller.GetAuditLogs();

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data.Items);
        Assert.All(response.Data.Items, log => Assert.Equal("testuser", log.UserName));
    }

    [Fact]
    public async Task GetAuditLogs_IncludesChangesData()
    {
        // Act
        var result = await _controller.GetAuditLogs(action: "UPDATE");

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var updateLog = response.Data.Items.FirstOrDefault(l => l.Action == "UPDATE");
        Assert.NotNull(updateLog);
        Assert.NotNull(updateLog.ChangesBefore);
        Assert.NotNull(updateLog.ChangesAfter);
    }

    [Fact]
    public async Task GetAuditLogs_WithUserIdFilter_ReturnsFilteredLogs()
    {
        // Act
        var result = await _controller.GetAuditLogs(userId: _testUser.Id);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<PagedResultDto<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(4, response.Data.TotalCount);
        Assert.All(response.Data.Items, log => Assert.Equal(_testUser.Id, log.UserId));
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithValidActivityId_ReturnsLogs()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(1);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(2, response.Data.Count);
        Assert.All(response.Data, log =>
        {
            Assert.Equal("Activities", log.TableAffected);
            Assert.Equal(1, log.RecordId);
        });
    }

    [Fact]
    public async Task GetActivityAuditLogs_WithNonExistentActivityId_ReturnsEmptyList()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(999);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetActivityAuditLogs_IncludesAllActions()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(1);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Contains(response.Data, log => log.Action == "CREATE");
        Assert.Contains(response.Data, log => log.Action == "UPDATE");
    }

    [Fact]
    public async Task GetActivityAuditLogs_IncludesUserName()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(1);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data);
        Assert.All(response.Data, log => Assert.Equal("testuser", log.UserName));
    }

    [Fact]
    public async Task GetActivityAuditLogs_IncludesChangesData()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(1);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var updateLog = response.Data.FirstOrDefault(l => l.Action == "UPDATE");
        Assert.NotNull(updateLog);
        Assert.NotNull(updateLog.ChangesBefore);
        Assert.NotNull(updateLog.ChangesAfter);
        Assert.Equal("{\"quantity\": 100}", updateLog.ChangesBefore);
        Assert.Equal("{\"quantity\": 150}", updateLog.ChangesAfter);
    }

    [Fact]
    public async Task GetActivityAuditLogs_OnlyReturnsLogsForSpecificActivity()
    {
        // Act
        var result = await _controller.GetActivityAuditLogs(2);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Mvc.OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<List<AuditLogDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Single(response.Data);
        Assert.All(response.Data, log => Assert.Equal(2, log.RecordId));
    }
}
