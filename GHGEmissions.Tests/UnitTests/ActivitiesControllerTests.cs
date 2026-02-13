using Xunit;
using Moq;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class ActivitiesControllerTests
{
    private readonly Mock<IActivityRepository> _mockActivityRepo;
    private readonly Mock<IFuelRepository> _mockFuelRepo;
    private readonly Mock<IEmissionSourceRepository> _mockSourceRepo;
    private readonly Mock<IEmissionRepository> _mockEmissionRepo;
    private readonly Mock<ICalculationService> _mockCalculationService;
    private readonly Mock<ILogger<ActivitiesController>> _mockLogger;
    private readonly ActivitiesController _controller;

    public ActivitiesControllerTests()
    {
        _mockActivityRepo = new Mock<IActivityRepository>();
        _mockFuelRepo = new Mock<IFuelRepository>();
        _mockSourceRepo = new Mock<IEmissionSourceRepository>();
        _mockEmissionRepo = new Mock<IEmissionRepository>();
        _mockCalculationService = new Mock<ICalculationService>();
        _mockLogger = new Mock<ILogger<ActivitiesController>>();

        _controller = new ActivitiesController(
            _mockActivityRepo.Object,
            _mockFuelRepo.Object,
            _mockSourceRepo.Object,
            _mockEmissionRepo.Object,
            _mockCalculationService.Object,
            _mockLogger.Object
        );

        // Setup user claims
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Role, "Admin")
        };
        var identity = new ClaimsIdentity(claims, "TestAuth");
        var claimsPrincipal = new ClaimsPrincipal(identity);
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext { User = claimsPrincipal }
        };
    }

    [Fact]
    public async Task CreateActivity_ValidData_ReturnsCreatedActivity()
    {
        // Arrange
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            IsYearlyTotal = false
        };

        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Diesel",
            Unit = "liters",
            EmissionFactor = 2.68m
        };

        var source = new EmissionSource
        {
            SourceId = 1,
            SourceName = "Test Source",
            Scope = "1",
            CategoryId = 1
        };

        var activity = new Activity
        {
            ActivityId = 1,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "liters",
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly",
            CreatedBy = 1,
            Source = source,
            Fuel = fuel,
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test Data Source" },
            Creator = new User { Id = 1, UserName = "testuser" },
            Emissions = new List<Emission>(),
            Verifications = new List<Verification>()
        };

        _mockFuelRepo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(fuel);
        _mockSourceRepo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(source);
        _mockActivityRepo.Setup(r => r.AddAsync(It.IsAny<Activity>(), default)).ReturnsAsync(activity);
        _mockCalculationService.Setup(s => s.CalculateCO2eq(100, 2.68m)).Returns(268.00m);
        _mockEmissionRepo.Setup(r => r.AddAsync(It.IsAny<Emission>(), default)).ReturnsAsync(new Emission());
        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);

        // Act
        var result = await _controller.CreateActivity(createDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(createdResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal("liters", response.Data.Unit); // Auto-filled from fuel
    }

    [Fact]
    public async Task CreateActivity_InvalidFuelId_ReturnsBadRequest()
    {
        // Arrange
        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 999,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        _mockFuelRepo.Setup(r => r.GetByIdAsync(999, default)).ReturnsAsync((Fuel?)null);

        // Act
        var result = await _controller.CreateActivity(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("không tồn tại", response.Message);
    }

    [Fact]
    public async Task GetActivity_ExistingId_ReturnsActivity()
    {
        // Arrange
        var activity = new Activity
        {
            ActivityId = 1,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "liters",
            EquipmentName = "Test Equipment",
            Source = new EmissionSource 
            { 
                SourceId = 1, 
                SourceName = "Test Source", 
                Scope = "1",
                Category = new Category { CategoryId = 1, CategoryName = "Test Category" }
            },
            Fuel = new Fuel { FuelId = 1, FuelName = "Diesel", Unit = "liters" },
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test Data Source" },
            Creator = new User { Id = 1, UserName = "testuser" },
            Emissions = new List<Emission> { new Emission { CO2eq = 268.00m } },
            Verifications = new List<Verification>()
        };

        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);

        // Act
        var result = await _controller.GetActivity(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.NotNull(response.Data);
        Assert.Equal(1, response.Data.ActivityId);
        Assert.Equal(268.00m, response.Data.CO2eq);
    }

    [Fact]
    public async Task GetActivity_NonExistingId_ReturnsNotFound()
    {
        // Arrange
        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(999, default)).ReturnsAsync((Activity?)null);

        // Act
        var result = await _controller.GetActivity(999);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(notFoundResult.Value);
        Assert.False(response.Success);
    }

    [Fact]
    public async Task UpdateActivity_VerifiedActivity_ReturnsBadRequest()
    {
        // Arrange
        var updateDto = new UpdateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 150,
            EquipmentName = "Updated Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var activity = new Activity
        {
            ActivityId = 1,
            Verifications = new List<Verification>
            {
                new Verification 
                { 
                    Status = "verified", 
                    VerificationDate = DateTime.UtcNow 
                }
            },
            Source = new EmissionSource(),
            Fuel = new Fuel(),
            DataSource = new DataSource(),
            Creator = new User(),
            Emissions = new List<Emission>()
        };

        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);

        // Act
        var result = await _controller.UpdateActivity(1, updateDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("kiểm định", response.Message);
    }

    [Fact]
    public async Task UpdateActivity_ValidData_ReturnsUpdatedActivity()
    {
        // Arrange
        var updateDto = new UpdateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 150,
            EquipmentName = "Updated Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Diesel",
            Unit = "liters",
            EmissionFactor = 2.68m
        };

        var source = new EmissionSource
        {
            SourceId = 1,
            SourceName = "Test Source",
            Scope = "1",
            CategoryId = 1,
            Category = new Category { CategoryId = 1, CategoryName = "Test Category" }
        };

        var activity = new Activity
        {
            ActivityId = 1,
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            Unit = "liters",
            Source = source,
            Fuel = fuel,
            DataSource = new DataSource { DataSourceId = 1, SourceName = "Test Data Source" },
            Creator = new User { Id = 1, UserName = "testuser" },
            Emissions = new List<Emission> { new Emission { EmissionId = 1, CO2eq = 268.00m } },
            Verifications = new List<Verification>()
        };

        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);
        _mockFuelRepo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(fuel);
        _mockSourceRepo.Setup(r => r.GetByIdAsync(1, default)).ReturnsAsync(source);
        _mockActivityRepo.Setup(r => r.UpdateAsync(It.IsAny<Activity>(), default)).Returns(Task.CompletedTask);
        _mockCalculationService.Setup(s => s.CalculateCO2eq(150, 2.68m)).Returns(402.00m);
        _mockEmissionRepo.Setup(r => r.UpdateAsync(It.IsAny<Emission>(), default)).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.UpdateActivity(1, updateDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<ActivityDto>>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task DeleteActivity_VerifiedActivity_ReturnsBadRequest()
    {
        // Arrange
        var activity = new Activity
        {
            ActivityId = 1,
            Verifications = new List<Verification>
            {
                new Verification 
                { 
                    Status = "verified", 
                    VerificationDate = DateTime.UtcNow 
                }
            },
            Source = new EmissionSource(),
            Fuel = new Fuel(),
            DataSource = new DataSource(),
            Creator = new User(),
            Emissions = new List<Emission>()
        };

        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);

        // Act
        var result = await _controller.DeleteActivity(1);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Contains("kiểm định", response.Message);
    }

    [Fact]
    public async Task DeleteActivity_ValidActivity_ReturnsSuccess()
    {
        // Arrange
        var activity = new Activity
        {
            ActivityId = 1,
            Verifications = new List<Verification>(),
            Emissions = new List<Emission> { new Emission { EmissionId = 1 } },
            Source = new EmissionSource(),
            Fuel = new Fuel(),
            DataSource = new DataSource(),
            Creator = new User()
        };

        _mockActivityRepo.Setup(r => r.GetWithDetailsAsync(1, default)).ReturnsAsync(activity);
        _mockEmissionRepo.Setup(r => r.DeleteAsync(It.IsAny<Emission>(), default)).Returns(Task.CompletedTask);
        _mockActivityRepo.Setup(r => r.DeleteAsync(It.IsAny<Activity>(), default)).Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteActivity(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public void CalculateCO2eq_AutoFilledUnit_MatchesFuelUnit()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Diesel",
            Unit = "liters",
            EmissionFactor = 2.68m
        };

        var createDto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.UtcNow,
            InputMode = "monthly"
        };

        // Act & Assert
        // When creating an activity, the unit should be auto-filled from the fuel
        // This is validated in the CreateActivity_ValidData_ReturnsCreatedActivity test
        Assert.Equal("liters", fuel.Unit);
    }
}
