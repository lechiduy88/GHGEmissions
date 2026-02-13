using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Configuration;
using Microsoft.AspNetCore.Mvc;
using Xunit;
using OfficeOpenXml;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;
using GHGEmissions.Infrastructure.Services;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace GHGEmissions.Tests.IntegrationTests;

public class ReportsControllerIntegrationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;
    private readonly ReportsController _controller;
    private readonly User _testUser;

    public ReportsControllerIntegrationTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"TestReportsDb_{Guid.NewGuid()}"));

        // Add logging
        services.AddLogging();

        // Add configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReportsPath"] = Path.Combine(Path.GetTempPath(), "TestReports", Guid.NewGuid().ToString())
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        // Add repositories
        services.AddScoped<IReportRepository, ReportRepository>();

        // Add services
        services.AddScoped<IExcelReportService, ExcelReportService>();

        // Configure Identity
        services.AddIdentity<User, IdentityRole<int>>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddDefaultTokenProviders();

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<ApplicationDbContext>();
        _context.Database.EnsureCreated();

        // Create test user
        _testUser = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com"
        };
        _context.Users.Add(_testUser);
        _context.SaveChanges();

        SeedTestData();

        // Create controller
        var reportRepository = _serviceProvider.GetRequiredService<IReportRepository>();
        var excelReportService = _serviceProvider.GetRequiredService<IExcelReportService>();
        var pdfReportService = _serviceProvider.GetRequiredService<IPdfReportService>();
        var logger = _serviceProvider.GetRequiredService<ILogger<ReportsController>>();

        _controller = new ReportsController(reportRepository, excelReportService, pdfReportService, logger);

        // Set up user context
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, _testUser.Id.ToString()),
            new Claim(ClaimTypes.Name, _testUser.UserName!)
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);

        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };
    }

    private void SeedTestData()
    {
        // Create scope
        var scope = new Scope
        {
            ScopeName = "Phạm vi 1",
            Description = "Phát thải trực tiếp"
        };
        _context.Scopes.Add(scope);
        _context.SaveChanges();

        // Create category
        var category = new Category
        {
            ScopeId = scope.ScopeId,
            CategoryName = "Đốt cháy cố định",
            Description = "Phát thải từ đốt cháy nhiên liệu"
        };
        _context.Categories.Add(category);
        _context.SaveChanges();

        // Create emission source
        var source = new EmissionSource
        {
            CategoryId = category.CategoryId,
            SourceName = "Lò hơi",
            Description = "Lò hơi công nghiệp"
        };
        _context.EmissionSources.Add(source);
        _context.SaveChanges();

        // Create fuel
        var fuel = new Fuel
        {
            FuelName = "Than",
            Unit = "kg",
            EmissionFactor = 2.5m,
            SourceReference = "IPCC 2006"
        };
        _context.Fuels.Add(fuel);
        _context.SaveChanges();

        // Create data source
        var dataSource = new DataSource
        {
            SourceName = "Hóa đơn",
            Description = "Dữ liệu từ hóa đơn"
        };
        _context.DataSources.Add(dataSource);
        _context.SaveChanges();

        // Create activity
        var activity = new Activity
        {
            SourceId = source.SourceId,
            FuelId = fuel.FuelId,
            Quantity = 100m,
            Unit = "kg",
            EquipmentName = "Lò hơi số 1",
            DataSourceId = dataSource.DataSourceId,
            Period = new DateTime(2024, 1, 1),
            InputMode = "monthly",
            CreatedBy = _testUser.Id
        };
        _context.Activities.Add(activity);
        _context.SaveChanges();

        // Create emission
        var emission = new Emission
        {
            ActivityId = activity.ActivityId,
            CO2eq = 250m,
            Scope = "1",
            CalculationMethod = "Direct calculation"
        };
        _context.Emissions.Add(emission);
        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateReport_WithValidData_ReturnsSuccess()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test Report",
            Period = "2024-01",
            Scope = null,
            Format = "excel"
        };

        // Act
        var result = await _controller.CreateReport(createDto, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ReportDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("Test Report", response.Data.Title);
        Assert.Equal("2024-01", response.Data.Period);
        Assert.Equal("excel", response.Data.Format);
    }

    [Fact]
    public async Task CreateReport_WithUnsupportedFormat_ReturnsBadRequest()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test Report",
            Period = "2024-01",
            Scope = null,
            Format = "unsupported"
        };

        // Act
        var result = await _controller.CreateReport(createDto, CancellationToken.None);

        // Assert
        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task GetReports_ReturnsAllReports()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test Report",
            Period = "2024-01",
            Format = "excel"
        };
        await _controller.CreateReport(createDto, CancellationToken.None);

        // Act
        var result = await _controller.GetReports(CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<ReportDto>>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data);
    }

    [Fact]
    public async Task GetReport_WithValidId_ReturnsReport()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test Report",
            Period = "2024-01",
            Format = "excel"
        };
        var createResult = await _controller.CreateReport(createDto, CancellationToken.None);
        var createOkResult = Assert.IsType<OkObjectResult>(createResult.Result);
        var createResponse = Assert.IsType<ApiResponseDto<ReportDto>>(createOkResult.Value);
        var reportId = createResponse.Data!.ReportId;

        // Act
        var result = await _controller.GetReport(reportId, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ReportDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(reportId, response.Data.ReportId);
    }

    [Fact]
    public async Task GetReport_WithInvalidId_ReturnsNotFound()
    {
        // Act
        var result = await _controller.GetReport(99999, CancellationToken.None);

        // Assert
        Assert.IsType<NotFoundObjectResult>(result.Result);
    }

    [Fact]
    public async Task DownloadReport_WithValidId_ReturnsFile()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test Report",
            Period = "2024-01",
            Format = "excel"
        };
        var createResult = await _controller.CreateReport(createDto, CancellationToken.None);
        var createOkResult = Assert.IsType<OkObjectResult>(createResult.Result);
        var createResponse = Assert.IsType<ApiResponseDto<ReportDto>>(createOkResult.Value);
        var reportId = createResponse.Data!.ReportId;

        // Act
        var result = await _controller.DownloadReport(reportId, CancellationToken.None);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(result);
        Assert.Equal("application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", fileResult.ContentType);
        Assert.NotEmpty(fileResult.FileContents);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _serviceProvider.Dispose();
    }
}
