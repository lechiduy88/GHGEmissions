using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.UnitTests;

public class DashboardControllerTests
{
    private IMemoryCache CreateMemoryCache()
    {
        return new MemoryCache(new MemoryCacheOptions());
    }

    [Fact]
    public async Task GetSummary_WithNoData_ReturnsZeroValues()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_NoData")
            .Options;

        using var context = new ApplicationDbContext(options);
        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetSummary(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(0, response.Data.TotalCO2eq);
        Assert.Equal(0, response.Data.Scope1);
        Assert.Equal(0, response.Data.Scope2);
        Assert.Equal(0, response.Data.Scope3);
    }

    [Fact]
    public async Task GetSummary_WithData_CalculatesTotalCO2eqCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_WithData")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetSummary(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(600m, response.Data.TotalCO2eq); // 100 + 200 + 300
        Assert.Equal(100m, response.Data.Scope1);
        Assert.Equal(200m, response.Data.Scope2);
        Assert.Equal(300m, response.Data.Scope3);
    }

    [Fact]
    public async Task GetSummary_WithData_CalculatesPercentagesCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Percentages")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetSummary(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult.Value);
        Assert.NotNull(response.Data);
        Assert.Equal(16.67m, response.Data.Scope1Percentage); // 100/600 * 100 = 16.67
        Assert.Equal(33.33m, response.Data.Scope2Percentage); // 200/600 * 100 = 33.33
        Assert.Equal(50m, response.Data.Scope3Percentage); // 300/600 * 100 = 50
    }

    [Fact]
    public async Task GetSummary_WithPeriodFilter_ReturnsPeriodInResponse()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Period")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        var periodFrom = new DateTime(2024, 1, 1);
        var periodTo = new DateTime(2024, 6, 30);

        // Act
        var result = await controller.GetSummary(periodFrom, periodTo);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult.Value);
        Assert.NotNull(response.Data);
        Assert.NotNull(response.Data.Period);
        Assert.Equal(periodFrom, response.Data.Period.From);
        Assert.Equal(periodTo, response.Data.Period.To);
    }

    // Helper method to seed test data
    private async Task SeedTestData(ApplicationDbContext context)
    {
        var activities = new List<Activity>
        {
            new Activity
            {
                ActivityId = 1,
                SourceId = 1,
                FuelId = 1,
                Quantity = 100m,
                Unit = "kg",
                EquipmentName = "Test Equipment 1",
                DataSourceId = 1,
                Period = new DateTime(2024, 1, 15),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 2,
                SourceId = 2,
                FuelId = 2,
                Quantity = 200m,
                Unit = "kWh",
                EquipmentName = "Test Equipment 2",
                DataSourceId = 1,
                Period = new DateTime(2024, 3, 20),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 3,
                SourceId = 3,
                FuelId = 3,
                Quantity = 300m,
                Unit = "liter",
                EquipmentName = "Test Equipment 3",
                DataSourceId = 1,
                Period = new DateTime(2024, 6, 10),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.Activities.AddRange(activities);
        await context.SaveChangesAsync();

        var emissions = new List<Emission>
        {
            new Emission
            {
                EmissionId = 1,
                ActivityId = 1,
                CO2eq = 100m,
                Scope = "1",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 2,
                ActivityId = 2,
                CO2eq = 200m,
                Scope = "2",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 3,
                ActivityId = 3,
                CO2eq = 300m,
                Scope = "3",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Emissions.AddRange(emissions);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetByScope_WithNoData_ReturnsEmptyScopes()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByScope_NoData")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByScope(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        var scopeList = response.Data.ToList();
        Assert.Equal(3, scopeList.Count);
        Assert.All(scopeList, scope => Assert.Equal(0, scope.TotalCO2eq));
        Assert.All(scopeList, scope => Assert.Equal(0, scope.ActivityCount));
    }

    [Fact]
    public async Task GetByScope_WithData_ReturnsCorrectTotals()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByScope_WithData")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByScope(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var scopeList = response.Data.ToList();
        Assert.Equal(3, scopeList.Count);

        var scope1 = scopeList.First(s => s.ScopeId == 1);
        Assert.Equal(100m, scope1.TotalCO2eq);
        Assert.Equal(1, scope1.ActivityCount);

        var scope2 = scopeList.First(s => s.ScopeId == 2);
        Assert.Equal(200m, scope2.TotalCO2eq);
        Assert.Equal(1, scope2.ActivityCount);

        var scope3 = scopeList.First(s => s.ScopeId == 3);
        Assert.Equal(300m, scope3.TotalCO2eq);
        Assert.Equal(1, scope3.ActivityCount);
    }

    [Fact]
    public async Task GetByScope_WithData_CalculatesPercentagesCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByScope_Percentages")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByScope(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var scopeList = response.Data.ToList();
        
        var scope1 = scopeList.First(s => s.ScopeId == 1);
        Assert.Equal(16.67m, scope1.Percentage); // 100/600 * 100 = 16.67

        var scope2 = scopeList.First(s => s.ScopeId == 2);
        Assert.Equal(33.33m, scope2.Percentage); // 200/600 * 100 = 33.33

        var scope3 = scopeList.First(s => s.ScopeId == 3);
        Assert.Equal(50m, scope3.Percentage); // 300/600 * 100 = 50
    }

    [Fact]
    public async Task GetByScope_WithPeriodFilter_FiltersCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByScope_PeriodFilter")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        var periodFrom = new DateTime(2024, 1, 1);
        var periodTo = new DateTime(2024, 3, 31);

        // Act
        var result = await controller.GetByScope(periodFrom, periodTo);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var scopeList = response.Data.ToList();
        
        // Only activities from Jan and Mar should be included (100 + 200 = 300)
        var scope1 = scopeList.First(s => s.ScopeId == 1);
        Assert.Equal(100m, scope1.TotalCO2eq);

        var scope2 = scopeList.First(s => s.ScopeId == 2);
        Assert.Equal(200m, scope2.TotalCO2eq);

        var scope3 = scopeList.First(s => s.ScopeId == 3);
        Assert.Equal(0m, scope3.TotalCO2eq); // June activity is filtered out
    }

    [Fact]
    public async Task GetByScope_OrdersByScopeDisplayOrder()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByScope_Order")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByScope(null, null);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var scopeList = response.Data.ToList();
        Assert.Equal(3, scopeList.Count);
        Assert.Equal(1, scopeList[0].ScopeId);
        Assert.Equal(2, scopeList[1].ScopeId);
        Assert.Equal(3, scopeList[2].ScopeId);
    }

    // Helper method to seed scopes
    private async Task SeedScopes(ApplicationDbContext context)
    {
        var scopes = new List<GHGEmissions.Core.Entities.Scope>
        {
            new GHGEmissions.Core.Entities.Scope
            {
                ScopeId = 1,
                ScopeName = "Phạm vi 1",
                Description = "Phát thải trực tiếp",
                DisplayOrder = 1,
                CreatedAt = DateTime.UtcNow
            },
            new GHGEmissions.Core.Entities.Scope
            {
                ScopeId = 2,
                ScopeName = "Phạm vi 2",
                Description = "Phát thải gián tiếp từ năng lượng",
                DisplayOrder = 2,
                CreatedAt = DateTime.UtcNow
            },
            new GHGEmissions.Core.Entities.Scope
            {
                ScopeId = 3,
                ScopeName = "Phạm vi 3",
                Description = "Phát thải gián tiếp khác",
                DisplayOrder = 3,
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Scopes.AddRange(scopes);
        await context.SaveChangesAsync();
    }

    [Fact]
    public async Task GetByTime_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_NoData")
            .Options;

        using var context = new ApplicationDbContext(options);
        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "month");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetByTime_GroupByMonth_ReturnsCorrectMonthlyData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_Monthly")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "month");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var timeSeriesList = response.Data.ToList();
        Assert.Equal(3, timeSeriesList.Count); // 3 different months

        // Check January data
        var jan = timeSeriesList.First(t => t.Period == "2024-01");
        Assert.Equal(100m, jan.Scope1);
        Assert.Equal(0m, jan.Scope2);
        Assert.Equal(0m, jan.Scope3);
        Assert.Equal(100m, jan.Total);

        // Check March data
        var mar = timeSeriesList.First(t => t.Period == "2024-03");
        Assert.Equal(0m, mar.Scope1);
        Assert.Equal(200m, mar.Scope2);
        Assert.Equal(0m, mar.Scope3);
        Assert.Equal(200m, mar.Total);

        // Check June data
        var jun = timeSeriesList.First(t => t.Period == "2024-06");
        Assert.Equal(0m, jun.Scope1);
        Assert.Equal(0m, jun.Scope2);
        Assert.Equal(300m, jun.Scope3);
        Assert.Equal(300m, jun.Total);
    }

    [Fact]
    public async Task GetByTime_GroupByQuarter_ReturnsCorrectQuarterlyData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_Quarterly")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "quarter");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var timeSeriesList = response.Data.ToList();
        Assert.Equal(2, timeSeriesList.Count); // Q1 and Q2

        // Check Q1 data (Jan + Mar)
        var q1 = timeSeriesList.First(t => t.Period == "2024-Q1");
        Assert.Equal(100m, q1.Scope1);
        Assert.Equal(200m, q1.Scope2);
        Assert.Equal(0m, q1.Scope3);
        Assert.Equal(300m, q1.Total);

        // Check Q2 data (Jun)
        var q2 = timeSeriesList.First(t => t.Period == "2024-Q2");
        Assert.Equal(0m, q2.Scope1);
        Assert.Equal(0m, q2.Scope2);
        Assert.Equal(300m, q2.Scope3);
        Assert.Equal(300m, q2.Total);
    }

    [Fact]
    public async Task GetByTime_GroupByYear_ReturnsCorrectYearlyData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_Yearly")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "year");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var timeSeriesList = response.Data.ToList();
        Assert.Single(timeSeriesList); // Only 2024

        var year2024 = timeSeriesList.First();
        Assert.Equal("2024", year2024.Period);
        Assert.Equal(100m, year2024.Scope1);
        Assert.Equal(200m, year2024.Scope2);
        Assert.Equal(300m, year2024.Scope3);
        Assert.Equal(600m, year2024.Total);
    }

    [Fact]
    public async Task GetByTime_WithPeriodFilter_FiltersCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_PeriodFilter")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        var periodFrom = new DateTime(2024, 1, 1);
        var periodTo = new DateTime(2024, 3, 31);

        // Act
        var result = await controller.GetByTime(periodFrom, periodTo, "month");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var timeSeriesList = response.Data.ToList();
        Assert.Equal(2, timeSeriesList.Count); // Only Jan and Mar, June is filtered out

        Assert.Contains(timeSeriesList, t => t.Period == "2024-01");
        Assert.Contains(timeSeriesList, t => t.Period == "2024-03");
        Assert.DoesNotContain(timeSeriesList, t => t.Period == "2024-06");
    }

    [Fact]
    public async Task GetByTime_WithInvalidGroupBy_ReturnsBadRequest()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_InvalidGroupBy")
            .Options;

        using var context = new ApplicationDbContext(options);
        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "invalid");

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("groupBy", response.Message);
    }

    [Fact]
    public async Task GetByTime_OrdersByPeriod_ReturnsDataInChronologicalOrder()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ByTime_Order")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetByTime(null, null, "month");

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var timeSeriesList = response.Data.ToList();
        Assert.Equal(3, timeSeriesList.Count);
        
        // Verify chronological order
        Assert.Equal("2024-01", timeSeriesList[0].Period);
        Assert.Equal("2024-03", timeSeriesList[1].Period);
        Assert.Equal("2024-06", timeSeriesList[2].Period);
    }

    [Fact]
    public async Task GetTopSources_WithNoData_ReturnsEmptyList()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_NoData")
            .Options;

        using var context = new ApplicationDbContext(options);
        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Empty(response.Data);
    }

    [Fact]
    public async Task GetTopSources_WithData_ReturnsTopSourcesOrderedByEmissions()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_WithData")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        
        var topSources = response.Data.ToList();
        Assert.Equal(3, topSources.Count); // We have 3 sources in test data

        // Verify order (highest to lowest)
        Assert.Equal("Source C", topSources[0].SourceName);
        Assert.Equal(300m, topSources[0].CO2eq);
        
        Assert.Equal("Source B", topSources[1].SourceName);
        Assert.Equal(200m, topSources[1].CO2eq);
        
        Assert.Equal("Source A", topSources[2].SourceName);
        Assert.Equal(100m, topSources[2].CO2eq);
    }

    [Fact]
    public async Task GetTopSources_CalculatesPercentagesCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_Percentages")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var topSources = response.Data.ToList();
        
        // Total = 100 + 200 + 300 = 600
        Assert.Equal(50m, topSources[0].Percentage); // 300/600 * 100 = 50
        Assert.Equal(33.33m, topSources[1].Percentage); // 200/600 * 100 = 33.33
        Assert.Equal(16.67m, topSources[2].Percentage); // 100/600 * 100 = 16.67
    }

    [Fact]
    public async Task GetTopSources_WithTopParameter_ReturnsCorrectNumberOfSources()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_TopParam")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 2);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var topSources = response.Data.ToList();
        Assert.Equal(2, topSources.Count); // Only top 2 requested

        Assert.Equal("Source C", topSources[0].SourceName);
        Assert.Equal("Source B", topSources[1].SourceName);
    }

    [Fact]
    public async Task GetTopSources_WithInvalidTopParameter_ReturnsBadRequest()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_InvalidTop")
            .Options;

        using var context = new ApplicationDbContext(options);
        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 0);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("top", response.Message);
    }

    [Fact]
    public async Task GetTopSources_WithPeriodFilter_FiltersCorrectly()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_PeriodFilter")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        var periodFrom = new DateTime(2024, 1, 1);
        var periodTo = new DateTime(2024, 3, 31);

        // Act
        var result = await controller.GetTopSources(periodFrom, periodTo, 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var topSources = response.Data.ToList();
        Assert.Equal(2, topSources.Count); // Only Source A and B (Source C is in June)

        Assert.Equal("Source B", topSources[0].SourceName);
        Assert.Equal(200m, topSources[0].CO2eq);
        
        Assert.Equal("Source A", topSources[1].SourceName);
        Assert.Equal(100m, topSources[1].CO2eq);
    }

    [Fact]
    public async Task GetTopSources_GroupsMultipleActivitiesFromSameSource()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_TopSources_Grouping")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesGroupingTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act
        var result = await controller.GetTopSources(null, null, 5);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult.Value);
        Assert.NotNull(response.Data);
        
        var topSources = response.Data.ToList();
        Assert.Single(topSources); // Only one source with multiple activities

        Assert.Equal("Source X", topSources[0].SourceName);
        Assert.Equal(500m, topSources[0].CO2eq); // 100 + 150 + 250 = 500
        Assert.Equal(100m, topSources[0].Percentage); // Only one source, so 100%
    }

    // Helper method to seed test data for top sources
    private async Task SeedTopSourcesTestData(ApplicationDbContext context)
    {
        var sources = new List<EmissionSource>
        {
            new EmissionSource
            {
                SourceId = 1,
                SourceName = "Source A",
                Scope = "1",
                CategoryId = 1,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new EmissionSource
            {
                SourceId = 2,
                SourceName = "Source B",
                Scope = "2",
                CategoryId = 2,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new EmissionSource
            {
                SourceId = 3,
                SourceName = "Source C",
                Scope = "3",
                CategoryId = 3,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.EmissionSources.AddRange(sources);
        await context.SaveChangesAsync();

        var activities = new List<Activity>
        {
            new Activity
            {
                ActivityId = 10,
                SourceId = 1,
                FuelId = 1,
                Quantity = 100m,
                Unit = "kg",
                EquipmentName = "Equipment A",
                DataSourceId = 1,
                Period = new DateTime(2024, 1, 15),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 11,
                SourceId = 2,
                FuelId = 2,
                Quantity = 200m,
                Unit = "kWh",
                EquipmentName = "Equipment B",
                DataSourceId = 1,
                Period = new DateTime(2024, 3, 20),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 12,
                SourceId = 3,
                FuelId = 3,
                Quantity = 300m,
                Unit = "liter",
                EquipmentName = "Equipment C",
                DataSourceId = 1,
                Period = new DateTime(2024, 6, 10),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.Activities.AddRange(activities);
        await context.SaveChangesAsync();

        var emissions = new List<Emission>
        {
            new Emission
            {
                EmissionId = 10,
                ActivityId = 10,
                CO2eq = 100m,
                Scope = "1",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 11,
                ActivityId = 11,
                CO2eq = 200m,
                Scope = "2",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 12,
                ActivityId = 12,
                CO2eq = 300m,
                Scope = "3",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Emissions.AddRange(emissions);
        await context.SaveChangesAsync();
    }

    // Helper method to seed test data for grouping test
    private async Task SeedTopSourcesGroupingTestData(ApplicationDbContext context)
    {
        var source = new EmissionSource
        {
            SourceId = 100,
            SourceName = "Source X",
            Scope = "1",
            CategoryId = 1,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        context.EmissionSources.Add(source);
        await context.SaveChangesAsync();

        var activities = new List<Activity>
        {
            new Activity
            {
                ActivityId = 100,
                SourceId = 100,
                FuelId = 1,
                Quantity = 100m,
                Unit = "kg",
                EquipmentName = "Equipment X1",
                DataSourceId = 1,
                Period = new DateTime(2024, 1, 15),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 101,
                SourceId = 100,
                FuelId = 1,
                Quantity = 150m,
                Unit = "kg",
                EquipmentName = "Equipment X2",
                DataSourceId = 1,
                Period = new DateTime(2024, 2, 20),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Activity
            {
                ActivityId = 102,
                SourceId = 100,
                FuelId = 1,
                Quantity = 250m,
                Unit = "kg",
                EquipmentName = "Equipment X3",
                DataSourceId = 1,
                Period = new DateTime(2024, 3, 10),
                InputMode = "monthly",
                IsYearlyTotal = false,
                CreatedBy = 1,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        context.Activities.AddRange(activities);
        await context.SaveChangesAsync();

        var emissions = new List<Emission>
        {
            new Emission
            {
                EmissionId = 100,
                ActivityId = 100,
                CO2eq = 100m,
                Scope = "1",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 101,
                ActivityId = 101,
                CO2eq = 150m,
                Scope = "1",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            },
            new Emission
            {
                EmissionId = 102,
                ActivityId = 102,
                CO2eq = 250m,
                Scope = "1",
                CalculationMethod = "emission_factor",
                CreatedAt = DateTime.UtcNow
            }
        };

        context.Emissions.AddRange(emissions);
        await context.SaveChangesAsync();
    }
}
