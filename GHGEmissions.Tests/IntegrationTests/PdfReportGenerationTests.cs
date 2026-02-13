using Xunit;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;
using GHGEmissions.Infrastructure.Services;

namespace GHGEmissions.Tests.IntegrationTests;

public class PdfReportGenerationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;
    private readonly ReportsController _controller;
    private readonly User _testUser;

    public PdfReportGenerationTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"TestPdfReportsDb_{Guid.NewGuid()}"));

        // Add logging
        services.AddLogging();

        // Add configuration
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ReportsPath"] = Path.Combine(Path.GetTempPath(), "TestPdfReports", Guid.NewGuid().ToString())
            })
            .Build();
        services.AddSingleton<IConfiguration>(configuration);

        // Add repositories
        services.AddScoped<IReportRepository, ReportRepository>();

        // Add services
        services.AddScoped<IExcelReportService, ExcelReportService>();
        services.AddScoped<IPdfReportService, PdfReportService>();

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
            UserName = "pdftestuser",
            Email = "pdftest@example.com",
            FullName = "PDF Test User"
        };
        _context.Users.Add(_testUser);
        _context.SaveChanges();

        SeedTestData();

        // Create controller
        var reportRepository = _serviceProvider.GetRequiredService<IReportRepository>();
        var excelReportService = _serviceProvider.GetRequiredService<IExcelReportService>();
        var pdfReportService = _serviceProvider.GetRequiredService<IPdfReportService>();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger<ReportsController>.Instance;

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
        _context.DataSources.Add(dataSource1);
        _context.Activities.Add(activity1);
        _context.Emissions.Add(emission1);
        _context.SaveChanges();
    }

    [Fact]
    public async Task CreateReport_WithPdfFormat_GeneratesPdfSuccessfully()
    {
        // Arrange
        var dto = new CreateReportDto
        {
            Title = "Test PDF Report",
            Period = "2024-01",
            Scope = "all",
            Format = "pdf"
        };

        // Act
        var result = await _controller.CreateReport(dto, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ReportDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("pdf", response.Data.Format);
        Assert.True(File.Exists(response.Data.FilePath));
        Assert.EndsWith(".pdf", response.Data.FilePath);
    }

    [Fact]
    public async Task CreateReport_WithPdfFormat_SavesMetadataToDatabase()
    {
        // Arrange
        var dto = new CreateReportDto
        {
            Title = "Test PDF Report with Metadata",
            Period = "2024-Q1",
            Scope = "Phạm vi 1",
            Format = "pdf"
        };

        // Act
        var result = await _controller.CreateReport(dto, CancellationToken.None);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ReportDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(dto.Title, response.Data.Title);
        Assert.Equal(dto.Period, response.Data.Period);
        Assert.Equal(dto.Scope, response.Data.Scope);
        Assert.Equal("pdf", response.Data.Format);
        Assert.Equal(_testUser.Id, response.Data.GeneratedBy);
    }

    [Fact]
    public async Task DownloadReport_WithPdfReport_ReturnsCorrectContentType()
    {
        // Arrange
        var createDto = new CreateReportDto
        {
            Title = "Test PDF Download",
            Period = "2024",
            Scope = "all",
            Format = "pdf"
        };

        var createResult = await _controller.CreateReport(createDto, CancellationToken.None);
        var createOkResult = Assert.IsType<OkObjectResult>(createResult.Result);
        var createResponse = Assert.IsType<ApiResponseDto<ReportDto>>(createOkResult.Value);
        var reportId = createResponse.Data!.ReportId;

        // Act
        var downloadResult = await _controller.DownloadReport(reportId, CancellationToken.None);

        // Assert
        var fileResult = Assert.IsType<FileContentResult>(downloadResult);
        Assert.Equal("application/pdf", fileResult.ContentType);
        Assert.NotNull(fileResult.FileContents);
        Assert.True(fileResult.FileContents.Length > 0);
    }

    [Fact]
    public async Task CreateReport_WithInvalidFormat_ReturnsBadRequest()
    {
        // Arrange
        var dto = new CreateReportDto
        {
            Title = "Test Invalid Format",
            Period = "2024-01",
            Scope = "all",
            Format = "invalid"
        };

        // Act
        var result = await _controller.CreateReport(dto, CancellationToken.None);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ReportDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Unsupported format", response.Message);
    }

    [Fact]
    public async Task CreateReport_PdfVsExcel_BothFormatsWork()
    {
        // Arrange
        var pdfDto = new CreateReportDto
        {
            Title = "PDF Report",
            Period = "2024-01",
            Scope = "all",
            Format = "pdf"
        };

        var excelDto = new CreateReportDto
        {
            Title = "Excel Report",
            Period = "2024-01",
            Scope = "all",
            Format = "excel"
        };

        // Act
        var pdfResult = await _controller.CreateReport(pdfDto, CancellationToken.None);
        var excelResult = await _controller.CreateReport(excelDto, CancellationToken.None);

        // Assert
        var pdfOkResult = Assert.IsType<OkObjectResult>(pdfResult.Result);
        var pdfResponse = Assert.IsType<ApiResponseDto<ReportDto>>(pdfOkResult.Value);
        Assert.True(pdfResponse.Success);
        Assert.EndsWith(".pdf", pdfResponse.Data!.FilePath);

        var excelOkResult = Assert.IsType<OkObjectResult>(excelResult.Result);
        var excelResponse = Assert.IsType<ApiResponseDto<ReportDto>>(excelOkResult.Value);
        Assert.True(excelResponse.Success);
        Assert.EndsWith(".xlsx", excelResponse.Data!.FilePath);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _serviceProvider.Dispose();
    }
}
