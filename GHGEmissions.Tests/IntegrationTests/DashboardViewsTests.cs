using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;
using Xunit;

namespace GHGEmissions.Tests.IntegrationTests;

public class DashboardViewsTests : IClassFixture<TestDatabaseFixture>
{
    private readonly ApplicationDbContext _context;

    public DashboardViewsTests(TestDatabaseFixture fixture)
    {
        _context = fixture.CreateContext();
    }

    [Fact]
    public async Task vw_EmissionsSummaryByScope_ShouldExist()
    {
        // Act - Query the view to verify it exists
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_EmissionsSummaryByScope")
            .ToListAsync();

        // Assert - No exception means the view exists
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_EmissionsTimeSeries_ShouldExist()
    {
        // Act
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_EmissionsTimeSeries")
            .ToListAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_TopEmissionSources_ShouldExist()
    {
        // Act
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_TopEmissionSources")
            .ToListAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_DashboardSummary_ShouldExist()
    {
        // Act
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_DashboardSummary")
            .ToListAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_EmissionsByCategory_ShouldExist()
    {
        // Act
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_EmissionsByCategory")
            .ToListAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_EmissionsVerificationStatus_ShouldExist()
    {
        // Act
        var result = await _context.Database
            .SqlQueryRaw<dynamic>("SELECT TOP 1 * FROM vw_EmissionsVerificationStatus")
            .ToListAsync();

        // Assert
        Assert.NotNull(result);
    }

    [Fact]
    public async Task vw_DashboardSummary_ShouldAggregateCorrectly()
    {
        // Arrange - Create test data
        var testActivity = new Core.Entities.Activity
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = new DateTime(2024, 1, 15),
            InputMode = "monthly",
            CreatedBy = 1
        };

        _context.Activities.Add(testActivity);
        await _context.SaveChangesAsync();

        var testEmission = new Core.Entities.Emission
        {
            ActivityId = testActivity.ActivityId,
            CO2eq = 250.50m,
            Scope = "1",
            CalculationMethod = "emission_factor"
        };

        _context.Emissions.Add(testEmission);
        await _context.SaveChangesAsync();

        // Act - Query the view
        var result = await _context.Database
            .SqlQueryRaw<DashboardSummaryView>(@"
                SELECT * FROM vw_DashboardSummary
                WHERE Year = 2024 AND Month = 1")
            .ToListAsync();

        // Assert
        Assert.NotEmpty(result);
        var summary = result.First();
        Assert.True(summary.Scope1Total >= 250.50m);
        Assert.True(summary.TotalCO2eq >= 250.50m);
    }
}

// View model classes for testing
public class DashboardSummaryView
{
    public int Year { get; set; }
    public int Month { get; set; }
    public DateTime Period { get; set; }
    public decimal Scope1Total { get; set; }
    public decimal Scope2Total { get; set; }
    public decimal Scope3Total { get; set; }
    public decimal TotalCO2eq { get; set; }
    public int Scope1ActivityCount { get; set; }
    public int Scope2ActivityCount { get; set; }
    public int Scope3ActivityCount { get; set; }
    public int TotalActivityCount { get; set; }
}
