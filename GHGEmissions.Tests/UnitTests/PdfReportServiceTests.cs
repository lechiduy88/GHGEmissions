using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Services;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Tests.UnitTests;

public class PdfReportServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly PdfReportService _service;
    private readonly string _testReportsPath;

    public PdfReportServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: $"TestDb_{Guid.NewGuid()}")
            .Options;

        _context = new ApplicationDbContext(options);

        _testReportsPath = Path.Combine(Path.GetTempPath(), "TestReports", Guid.NewGuid().ToString());
        Directory.CreateDirectory(_testReportsPath);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReportsPath"] = _testReportsPath
            })
            .Build();

        var chartService = new ChartService();
        _service = new PdfReportService(_context, chartService, configuration);

        SeedTestData();
    }

    private void SeedTestData()
    {
        var scope1 = new Scope
        {
            ScopeId = 1,
            ScopeName = "Phạm vi 1",
            Description = "Phát thải trực tiếp"
        };

        var category1 = new Category
        {
            CategoryId = 1,
            ScopeId = 1,
            CategoryName = "Đốt cháy cố định",
            Description = "Phát thải từ đốt cháy nhiên liệu tại nguồn cố định"
        };

        var source1 = new EmissionSource
        {
            SourceId = 1,
            CategoryId = 1,
            SourceName = "Lò hơi",
            Description = "Lò hơi công nghiệp"
        };

        var fuel1 = new Fuel
        {
            FuelId = 1,
            FuelName = "Than",
            Unit = "kg",
            EmissionFactor = 2.5m,
            SourceReference = "IPCC 2006"
        };

        var unit1 = new Unit
        {
            UnitId = 1,
            UnitName = "kg",
            Description = "Kilogram"
        };

        var dataSource1 = new DataSource
        {
            DataSourceId = 1,
            SourceName = "Hóa đơn",
            Description = "Dữ liệu từ hóa đơn"
        };

        var activity1 = new Activity
        {
            ActivityId = 1,
            SourceId = 1,
            FuelId = 1,
            Quantity = 1000,
            Unit = "kg",
            EquipmentName = "Lò hơi số 1",
            DataSourceId = 1,
            Period = new DateTime(2024, 1, 1),
            InputMode = "monthly",
            IsYearlyTotal = false,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow
        };

        var emission1 = new Emission
        {
            EmissionId = 1,
            ActivityId = 1,
            CO2eq = 2500,
            CalculationMethod = "emission_factor",
            CreatedAt = DateTime.UtcNow
        };

        _context.Scopes.Add(scope1);
        _context.Categories.Add(category1);
        _context.EmissionSources.Add(source1);
        _context.Fuels.Add(fuel1);
        _context.Units.Add(unit1);
        _context.DataSources.Add(dataSource1);
        _context.Activities.Add(activity1);
        _context.Emissions.Add(emission1);
        _context.SaveChanges();
    }

    [Fact]
    public async Task GenerateReportAsync_WithValidPeriod_CreatesPdfFile()
    {
        // Arrange
        var period = "2024-01";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        Assert.EndsWith(".pdf", filePath);
        Assert.Contains("Report_2024-01", filePath);
    }

    [Fact]
    public async Task GenerateReportAsync_WithScope_FiltersActivities()
    {
        // Arrange
        var period = "2024";
        var scope = "Phạm vi 1";

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        Assert.Contains("Phạm vi 1", Path.GetFileName(filePath).Replace("_", " "));
    }

    [Fact]
    public async Task GenerateReportAsync_WithQuarterPeriod_CreatesPdfFile()
    {
        // Arrange
        var period = "2024-Q1";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        Assert.Contains("2024-Q1", filePath);
    }

    [Fact]
    public async Task GenerateReportAsync_WithYearPeriod_CreatesPdfFile()
    {
        // Arrange
        var period = "2024";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        Assert.Contains("2024", filePath);
    }

    [Fact]
    public async Task GenerateReportAsync_WithNoActivities_CreatesEmptyReport()
    {
        // Arrange
        var period = "2025-01"; // Period with no activities
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        
        // Verify file is not empty (should have headers and structure)
        var fileInfo = new FileInfo(filePath);
        Assert.True(fileInfo.Length > 0);
    }

    [Fact]
    public async Task GenerateReportAsync_CreatesReportsDirectory_IfNotExists()
    {
        // Arrange
        var newReportsPath = Path.Combine(Path.GetTempPath(), "NewTestReports", Guid.NewGuid().ToString());
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReportsPath"] = newReportsPath
            })
            .Build();

        var service = new PdfReportService(_context, new ChartService(), configuration);
        var period = "2024-01";

        // Act
        var filePath = await service.GenerateReportAsync(period, null);

        // Assert
        Assert.True(Directory.Exists(newReportsPath));
        Assert.True(File.Exists(filePath));

        // Cleanup
        if (Directory.Exists(newReportsPath))
        {
            Directory.Delete(newReportsPath, true);
        }
    }

    [Fact]
    public async Task GenerateReportAsync_WithMultipleActivities_IncludesAllInReport()
    {
        // Arrange
        var activity2 = new Activity
        {
            ActivityId = 2,
            SourceId = 1,
            FuelId = 1,
            Quantity = 500,
            Unit = "kg",
            EquipmentName = "Lò hơi số 2",
            DataSourceId = 1,
            Period = new DateTime(2024, 1, 15),
            InputMode = "monthly",
            IsYearlyTotal = false,
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow
        };

        var emission2 = new Emission
        {
            EmissionId = 2,
            ActivityId = 2,
            CO2eq = 1250,
            CalculationMethod = "emission_factor",
            CreatedAt = DateTime.UtcNow
        };

        _context.Activities.Add(activity2);
        _context.Emissions.Add(emission2);
        await _context.SaveChangesAsync();

        var period = "2024-01";

        // Act
        var filePath = await _service.GenerateReportAsync(period, null);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        
        // Verify file size is reasonable for multiple activities
        var fileInfo = new FileInfo(filePath);
        Assert.True(fileInfo.Length > 1000); // Should be larger with more data
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();

        if (Directory.Exists(_testReportsPath))
        {
            Directory.Delete(_testReportsPath, true);
        }
    }
}
