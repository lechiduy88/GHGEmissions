using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;
using Xunit;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;

namespace GHGEmissions.Tests.UnitTests;

public class FuelsControllerTests
{
    private readonly Mock<IFuelRepository> _mockFuelRepository;
    private readonly Mock<ILogger<FuelsController>> _mockLogger;
    private readonly FuelsController _controller;

    public FuelsControllerTests()
    {
        _mockFuelRepository = new Mock<IFuelRepository>();
        _mockLogger = new Mock<ILogger<FuelsController>>();
        _controller = new FuelsController(
            _mockFuelRepository.Object,
            _mockLogger.Object
        );
    }

    #region GetFuels Tests

    [Fact]
    public async Task GetFuels_ReturnsAllFuels_WhenNoFiltersApplied()
    {
        // Arrange
        var fuels = new List<Fuel>
        {
            new Fuel
            {
                FuelId = 1,
                FuelName = "Dầu DO",
                Unit = "lít",
                EmissionFactor = 2.68m,
                SourceReference = "IPCC 2006",
                Version = 1,
                EffectiveDate = DateTime.UtcNow,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            },
            new Fuel
            {
                FuelId = 2,
                FuelName = "Xăng",
                Unit = "lít",
                EmissionFactor = 2.31m,
                SourceReference = "IPCC 2006",
                Version = 1,
                EffectiveDate = DateTime.UtcNow,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            }
        };

        _mockFuelRepository.Setup(repo => repo.GetAllAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(fuels);

        // Act
        var result = await _controller.GetFuels(false);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<FuelDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy danh sách nhiên liệu thành công", response.Message);
        
        var fuelDtos = response.Data.ToList();
        Assert.Equal(2, fuelDtos.Count);
        Assert.Equal("Dầu DO", fuelDtos[0].FuelName);
        Assert.Equal(2.68m, fuelDtos[0].EmissionFactor);
    }

    [Fact]
    public async Task GetFuels_ReturnsActiveFuelsOnly_WhenActiveOnlyIsTrue()
    {
        // Arrange
        var activeFuels = new List<Fuel>
        {
            new Fuel
            {
                FuelId = 1,
                FuelName = "Dầu DO",
                Unit = "lít",
                EmissionFactor = 2.68m,
                IsActive = true
            }
        };

        _mockFuelRepository.Setup(repo => repo.GetActiveFuelsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(activeFuels);

        // Act
        var result = await _controller.GetFuels(true);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<FuelDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        var fuelDtos = response.Data.ToList();
        Assert.Single(fuelDtos);
        Assert.True(fuelDtos[0].IsActive);
    }

    #endregion

    #region GetFuel Tests

    [Fact]
    public async Task GetFuel_ReturnsFuel_WhenFuelExists()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m,
            SourceReference = "IPCC 2006",
            Version = 1,
            EffectiveDate = DateTime.UtcNow,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fuel);

        // Act
        var result = await _controller.GetFuel(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy thông tin nhiên liệu thành công", response.Message);
        Assert.Equal("Dầu DO", response.Data.FuelName);
        Assert.Equal(2.68m, response.Data.EmissionFactor);
    }

    [Fact]
    public async Task GetFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel?)null);

        // Act
        var result = await _controller.GetFuel(999);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", response.Message);
    }

    #endregion

    #region CreateFuel Tests

    [Fact]
    public async Task CreateFuel_ReturnsCreatedFuel_WhenDataIsValid()
    {
        // Arrange
        var createDto = new CreateFuelDto
        {
            FuelName = "Dầu FO",
            Unit = "lít",
            EmissionFactor = 3.15m,
            SourceReference = "IPCC 2006",
            IsActive = true
        };

        _mockFuelRepository.Setup(repo => repo.GetByNameAsync(createDto.FuelName, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel?)null);

        _mockFuelRepository.Setup(repo => repo.AddAsync(It.IsAny<Fuel>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel fuel, CancellationToken ct) => fuel);

        // Act
        var result = await _controller.CreateFuel(createDto);

        // Assert
        var createdResult = Assert.IsType<CreatedAtActionResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(createdResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Tạo nhiên liệu thành công", response.Message);
        Assert.Equal("Dầu FO", response.Data.FuelName);
        Assert.Equal(3.15m, response.Data.EmissionFactor);
        Assert.Equal(1, response.Data.Version);
    }

    [Fact]
    public async Task CreateFuel_ReturnsBadRequest_WhenFuelNameAlreadyExists()
    {
        // Arrange
        var createDto = new CreateFuelDto
        {
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m
        };

        var existingFuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m
        };

        _mockFuelRepository.Setup(repo => repo.GetByNameAsync(createDto.FuelName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingFuel);

        // Act
        var result = await _controller.CreateFuel(createDto);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Nhiên liệu đã tồn tại", response.Message);
    }

    #endregion

    #region UpdateFuel Tests

    [Fact]
    public async Task UpdateFuel_ReturnsUpdatedFuel_WhenDataIsValid()
    {
        // Arrange
        var existingFuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m,
            Version = 1,
            EffectiveDate = DateTime.UtcNow.AddMonths(-1),
            IsActive = true,
            CreatedAt = DateTime.UtcNow.AddMonths(-1),
            UpdatedAt = DateTime.UtcNow.AddMonths(-1)
        };

        var updateDto = new UpdateFuelDto
        {
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.70m, // Changed emission factor
            SourceReference = "IPCC 2019",
            IsActive = true
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existingFuel);

        _mockFuelRepository.Setup(repo => repo.FirstOrDefaultAsync(
            It.IsAny<System.Linq.Expressions.Expression<Func<Fuel, bool>>>(),
            It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel?)null);

        _mockFuelRepository.Setup(repo => repo.UpdateAsync(It.IsAny<Fuel>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.UpdateFuel(1, updateDto);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Cập nhật nhiên liệu thành công", response.Message);
        Assert.Equal(2.70m, response.Data.EmissionFactor);
        Assert.Equal(2, response.Data.Version); // Version should increment
    }

    [Fact]
    public async Task UpdateFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        var updateDto = new UpdateFuelDto
        {
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel?)null);

        // Act
        var result = await _controller.UpdateFuel(999, updateDto);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<FuelDto>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", response.Message);
    }

    #endregion

    #region DeleteFuel Tests

    [Fact]
    public async Task DeleteFuel_ReturnsSuccess_WhenFuelHasNoActivities()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m,
            Activities = new List<Activity>()
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            1,
            It.IsAny<System.Linq.Expressions.Expression<Func<Fuel, object>>[]>()))
            .ReturnsAsync(fuel);

        _mockFuelRepository.Setup(repo => repo.DeleteAsync(fuel, It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.DeleteFuel(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Xóa nhiên liệu thành công", response.Message);
    }

    [Fact]
    public async Task DeleteFuel_ReturnsBadRequest_WhenFuelHasActivities()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.68m,
            Activities = new List<Activity>
            {
                new Activity { ActivityId = 1, FuelId = 1 }
            }
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            1,
            It.IsAny<System.Linq.Expressions.Expression<Func<Fuel, object>>[]>()))
            .ReturnsAsync(fuel);

        // Act
        var result = await _controller.DeleteFuel(1);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(badRequestResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không thể xóa nhiên liệu", response.Message);
    }

    [Fact]
    public async Task DeleteFuel_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        _mockFuelRepository.Setup(repo => repo.GetByIdWithIncludesAsync(
            999,
            It.IsAny<System.Linq.Expressions.Expression<Func<Fuel, object>>[]>()))
            .ReturnsAsync((Fuel?)null);

        // Act
        var result = await _controller.DeleteFuel(999);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", response.Message);
    }

    #endregion

    #region GetEmissionFactorHistory Tests

    [Fact]
    public async Task GetEmissionFactorHistory_ReturnsHistory_WhenFuelExists()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelId = 1,
            FuelName = "Dầu DO",
            Unit = "lít",
            EmissionFactor = 2.70m,
            Version = 2
        };

        var history = new List<Fuel>
        {
            new Fuel
            {
                FuelId = 1,
                FuelName = "Dầu DO",
                Unit = "lít",
                EmissionFactor = 2.70m,
                Version = 2,
                EffectiveDate = DateTime.UtcNow
            },
            new Fuel
            {
                FuelId = 1,
                FuelName = "Dầu DO",
                Unit = "lít",
                EmissionFactor = 2.68m,
                Version = 1,
                EffectiveDate = DateTime.UtcNow.AddMonths(-6)
            }
        };

        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(1, It.IsAny<CancellationToken>()))
            .ReturnsAsync(fuel);

        _mockFuelRepository.Setup(repo => repo.GetEmissionFactorHistoryAsync("Dầu DO", It.IsAny<CancellationToken>()))
            .ReturnsAsync(history);

        // Act
        var result = await _controller.GetEmissionFactorHistory(1);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<FuelDto>>>(okResult.Value);
        
        Assert.True(response.Success);
        Assert.Equal("Lấy lịch sử hệ số phát thải thành công", response.Message);
        
        var historyDtos = response.Data.ToList();
        Assert.Equal(2, historyDtos.Count);
        Assert.Equal(2, historyDtos[0].Version);
        Assert.Equal(2.70m, historyDtos[0].EmissionFactor);
    }

    [Fact]
    public async Task GetEmissionFactorHistory_ReturnsNotFound_WhenFuelDoesNotExist()
    {
        // Arrange
        _mockFuelRepository.Setup(repo => repo.GetByIdAsync(999, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Fuel?)null);

        // Act
        var result = await _controller.GetEmissionFactorHistory(999);

        // Assert
        var notFoundResult = Assert.IsType<NotFoundObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<IEnumerable<FuelDto>>>(notFoundResult.Value);
        
        Assert.False(response.Success);
        Assert.Equal("Không tìm thấy nhiên liệu", response.Message);
    }

    #endregion
}
