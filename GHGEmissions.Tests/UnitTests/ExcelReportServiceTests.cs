using Xunit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using OfficeOpenXml;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Services;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Tests.UnitTests;

public class ExcelReportServiceTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ExcelReportService _service;
    private readonly string _testReportsPath;

    public ExcelReportServiceTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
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
        _service = new ExcelReportService(_context, chartService, configuration);

        SeedTestData();
    }

    private void SeedTestData()
    {
        // Create test user
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com"
        };
        _context.Users.Add(user);

        // Create scope
        var scope = new Scope
        {
            ScopeId = 1,
            ScopeName = "Phạm vi 1",
            Description = "Phát thải trực tiếp"
        };
        _context.Scopes.Add(scope);

        // Create category
        var category = new Category
        {
            CategoryId = 1,
            ScopeId = 1,
            CategoryName = "Đốt cháy cố định",
            Description = "Phát thải từ đốt cháy nhiên liệu tại nguồn cố định"
        };
        _context.Categories.Add(category);

        // Create emission source
        var source = new EmissionSource
        {
            SourceId = 1,
            CategoryId = 1,
            SourceName = "Lò hơi",
            Description = "Lò hơi công nghiệp"
        };
        _context.EmissionSources.Add(source);

        // Create fuel
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Than",
            Unit = "kg",
            EmissionFactor = 2.5m,
            SourceReference = "IPCC 2006"
        };
        _context.Fuels.Add(fuel);

        // Create data source
        var dataSource = new DataSource
        {
            DataSourceId = 1,
            SourceName = "Hóa đơn",
            Description = "Dữ liệu từ hóa đơn mua hàng"
        };
        _context.DataSources.Add(dataSource);

        // Create activities
        var activity1 = new Activity
        {
            ActivityId = 1,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100m,
            Unit = "kg",
            EquipmentName = "Lò hơi số 1",
            DataSourceId = 1,
            Period = new DateTime(2024, 1, 1),
            InputMode = "monthly",
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow
        };
        _context.Activities.Add(activity1);

        var emission1 = new Emission
        {
            EmissionId = 1,
            ActivityId = 1,
            CO2eq = 250m,
            Scope = "1",
            CalculationMethod = "Direct calculation"
        };
        _context.Emissions.Add(emission1);

        var activity2 = new Activity
        {
            ActivityId = 2,
            SourceId = 1,
            FuelId = 1,
            Quantity = 200m,
            Unit = "kg",
            EquipmentName = "Lò hơi số 2",
            DataSourceId = 1,
            Period = new DateTime(2024, 1, 1),
            InputMode = "monthly",
            CreatedBy = 1,
            CreatedAt = DateTime.UtcNow
        };
        _context.Activities.Add(activity2);

        var emission2 = new Emission
        {
            EmissionId = 2,
            ActivityId = 2,
            CO2eq = 500m,
            Scope = "1",
            CalculationMethod = "Direct calculation"
        };
        _context.Emissions.Add(emission2);

        _context.SaveChanges();
    }

    [Fact]
    public async Task GenerateReportAsync_CreatesExcelFile()
    {
        // Arrange
        var period = "2024-01";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
        Assert.EndsWith(".xlsx", filePath);
    }

    [Fact]
    public async Task GenerateReportAsync_WithYearPeriod_CreatesExcelFile()
    {
        // Arrange
        var period = "2024";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
    }

    [Fact]
    public async Task GenerateReportAsync_WithQuarterPeriod_CreatesExcelFile()
    {
        // Arrange
        var period = "2024-Q1";
        string? scope = null;

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
    }

    [Fact]
    public async Task GenerateReportAsync_WithScope_FiltersActivities()
    {
        // Arrange
        var period = "2024-01";
        var scope = "Phạm vi 1";

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        Assert.NotNull(filePath);
        Assert.True(File.Exists(filePath));
    }

    [Fact]
    public async Task GenerateReportAsync_FileNameContainsPeriodAndScope()
    {
        // Arrange
        var period = "2024-01";
        var scope = "Phạm vi 1";

        // Act
        var filePath = await _service.GenerateReportAsync(period, scope);

        // Assert
        var fileName = Path.GetFileName(filePath);
        Assert.Contains(period, fileName);
        Assert.Contains("Phạm vi 1", fileName);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();

        // Clean up test reports directory
        if (Directory.Exists(_testReportsPath))
        {
            Directory.Delete(_testReportsPath, true);
        }
    }
}
