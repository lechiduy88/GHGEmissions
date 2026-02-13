using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Caching.Memory;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Tests.UnitTests;

public class DashboardCachingTests
{
    private IMemoryCache CreateMemoryCache()
    {
        return new MemoryCache(new MemoryCacheOptions());
    }

    [Fact]
    public async Task GetSummary_SecondCall_ReturnsCachedData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Caching_Summary")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        // Act - First call
        var result1 = await controller.GetSummary(null, null);
        var okResult1 = Assert.IsType<OkObjectResult>(result1.Result);
        var response1 = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult1.Value);

        // Act - Second call (should use cache)
        var result2 = await controller.GetSummary(null, null);
        var okResult2 = Assert.IsType<OkObjectResult>(result2.Result);
        var response2 = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult2.Value);

        // Assert
        Assert.True(response1.Success);
        Assert.True(response2.Success);
        Assert.NotNull(response1.Data);
        Assert.NotNull(response2.Data);
        
        // Verify both calls return the same data
        Assert.Equal(response1.Data.TotalCO2eq, response2.Data.TotalCO2eq);
        Assert.Equal(response1.Data.Scope1, response2.Data.Scope1);
        Assert.Equal(response1.Data.Scope2, response2.Data.Scope2);
        Assert.Equal(response1.Data.Scope3, response2.Data.Scope3);
        
        // Verify second call mentions cache in message
        Assert.Contains("cache", response2.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetByScope_SecondCall_ReturnsCachedData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Caching_ByScope")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedScopes(context);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act - First call
        var result1 = await controller.GetByScope(null, null);
        var okResult1 = Assert.IsType<OkObjectResult>(result1.Result);
        var response1 = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult1.Value);

        // Act - Second call (should use cache)
        var result2 = await controller.GetByScope(null, null);
        var okResult2 = Assert.IsType<OkObjectResult>(result2.Result);
        var response2 = Assert.IsType<ApiResponseDto<IEnumerable<ScopeEmissionDto>>>(okResult2.Value);

        // Assert
        Assert.True(response1.Success);
        Assert.True(response2.Success);
        Assert.NotNull(response1.Data);
        Assert.NotNull(response2.Data);
        
        var scopeList1 = response1.Data.ToList();
        var scopeList2 = response2.Data.ToList();
        
        Assert.Equal(scopeList1.Count, scopeList2.Count);
        Assert.Equal(scopeList1[0].TotalCO2eq, scopeList2[0].TotalCO2eq);
        
        // Verify second call mentions cache in message
        Assert.Contains("cache", response2.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetByTime_SecondCall_ReturnsCachedData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Caching_ByTime")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act - First call
        var result1 = await controller.GetByTime(null, null, "month");
        var okResult1 = Assert.IsType<OkObjectResult>(result1.Result);
        var response1 = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult1.Value);

        // Act - Second call (should use cache)
        var result2 = await controller.GetByTime(null, null, "month");
        var okResult2 = Assert.IsType<OkObjectResult>(result2.Result);
        var response2 = Assert.IsType<ApiResponseDto<IEnumerable<TimeSeriesDataDto>>>(okResult2.Value);

        // Assert
        Assert.True(response1.Success);
        Assert.True(response2.Success);
        Assert.NotNull(response1.Data);
        Assert.NotNull(response2.Data);
        
        var timeSeriesList1 = response1.Data.ToList();
        var timeSeriesList2 = response2.Data.ToList();
        
        Assert.Equal(timeSeriesList1.Count, timeSeriesList2.Count);
        Assert.Equal(timeSeriesList1[0].Total, timeSeriesList2[0].Total);
        
        // Verify second call mentions cache in message
        Assert.Contains("cache", response2.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetTopSources_SecondCall_ReturnsCachedData()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Caching_TopSources")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTopSourcesTestData(context);

        var emissionRepository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(emissionRepository, scopeRepository, logger, cache);

        // Act - First call
        var result1 = await controller.GetTopSources(null, null, 5);
        var okResult1 = Assert.IsType<OkObjectResult>(result1.Result);
        var response1 = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult1.Value);

        // Act - Second call (should use cache)
        var result2 = await controller.GetTopSources(null, null, 5);
        var okResult2 = Assert.IsType<OkObjectResult>(result2.Result);
        var response2 = Assert.IsType<ApiResponseDto<IEnumerable<TopSourceDto>>>(okResult2.Value);

        // Assert
        Assert.True(response1.Success);
        Assert.True(response2.Success);
        Assert.NotNull(response1.Data);
        Assert.NotNull(response2.Data);
        
        var topSources1 = response1.Data.ToList();
        var topSources2 = response2.Data.ToList();
        
        Assert.Equal(topSources1.Count, topSources2.Count);
        Assert.Equal(topSources1[0].CO2eq, topSources2[0].CO2eq);
        
        // Verify second call mentions cache in message
        Assert.Contains("cache", response2.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task GetSummary_DifferentParameters_UsesDifferentCacheKeys()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Caching_DifferentKeys")
            .Options;

        using var context = new ApplicationDbContext(options);
        await SeedTestData(context);

        var repository = new GHGEmissions.Infrastructure.Repositories.EmissionRepository(context);
        var scopeRepository = new GHGEmissions.Infrastructure.Repositories.Repository<GHGEmissions.Core.Entities.Scope>(context);
        var logger = new Mock<ILogger<DashboardController>>().Object;
        var cache = CreateMemoryCache();
        var controller = new DashboardController(repository, scopeRepository, logger, cache);

        var periodFrom1 = new DateTime(2024, 1, 1);
        var periodTo1 = new DateTime(2024, 3, 31);
        
        var periodFrom2 = new DateTime(2024, 1, 1);
        var periodTo2 = new DateTime(2024, 6, 30);

        // Act - Call with first period
        var result1 = await controller.GetSummary(periodFrom1, periodTo1);
        var okResult1 = Assert.IsType<OkObjectResult>(result1.Result);
        var response1 = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult1.Value);

        // Act - Call with different period (should not use cache from first call)
        var result2 = await controller.GetSummary(periodFrom2, periodTo2);
        var okResult2 = Assert.IsType<OkObjectResult>(result2.Result);
        var response2 = Assert.IsType<ApiResponseDto<DashboardSummaryDto>>(okResult2.Value);

        // Assert
        Assert.True(response1.Success);
        Assert.True(response2.Success);
        Assert.NotNull(response1.Data);
        Assert.NotNull(response2.Data);
        
        // Different periods should return different totals
        Assert.NotEqual(response1.Data.TotalCO2eq, response2.Data.TotalCO2eq);
        
        // First call should not mention cache
        Assert.DoesNotContain("cache", response1.Message, StringComparison.OrdinalIgnoreCase);
        
        // Second call should also not mention cache (different cache key)
        Assert.DoesNotContain("cache", response2.Message, StringComparison.OrdinalIgnoreCase);
    }

    // Helper methods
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
}
