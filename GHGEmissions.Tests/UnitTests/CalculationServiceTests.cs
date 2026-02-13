using GHGEmissions.Application.Services;
using GHGEmissions.Core.Interfaces;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

/// <summary>
/// Unit tests for CalculationService
/// Validates: Requirements 3.6, 11.1, 11.4
/// </summary>
public class CalculationServiceTests
{
    private readonly ICalculationService _calculationService;

    public CalculationServiceTests()
    {
        _calculationService = new CalculationService();
    }

    [Fact]
    public void CalculateCO2eq_WithValidInputs_ReturnsCorrectResult()
    {
        // Arrange
        decimal quantity = 100m;
        decimal emissionFactor = 2.5m;
        decimal expected = 250.00m;

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_RoundsTo2DecimalPlaces()
    {
        // Arrange
        decimal quantity = 10.123m;
        decimal emissionFactor = 3.456m;
        decimal expected = 34.99m; // 10.123 * 3.456 = 34.985088, rounded to 34.99

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithZeroQuantity_ReturnsZero()
    {
        // Arrange
        decimal quantity = 0m;
        decimal emissionFactor = 2.5m;
        decimal expected = 0.00m;

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithZeroEmissionFactor_ReturnsZero()
    {
        // Arrange
        decimal quantity = 100m;
        decimal emissionFactor = 0m;
        decimal expected = 0.00m;

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithBothZero_ReturnsZero()
    {
        // Arrange
        decimal quantity = 0m;
        decimal emissionFactor = 0m;
        decimal expected = 0.00m;

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithSmallValues_RoundsCorrectly()
    {
        // Arrange
        decimal quantity = 0.001m;
        decimal emissionFactor = 0.001m;
        decimal expected = 0.00m; // 0.000001 rounds to 0.00

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithLargeValues_CalculatesCorrectly()
    {
        // Arrange
        decimal quantity = 1000000m;
        decimal emissionFactor = 2.345m;
        decimal expected = 2345000.00m;

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithDecimalQuantityAndFactor_RoundsCorrectly()
    {
        // Arrange
        decimal quantity = 123.456m;
        decimal emissionFactor = 7.89m;
        decimal expected = 974.07m; // 123.456 * 7.89 = 974.06784, rounded to 974.07

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData(50, 1.5, 75.00)]
    [InlineData(100, 2.5, 250.00)]
    [InlineData(75.5, 3.2, 241.60)]
    [InlineData(1000, 0.5, 500.00)]
    [InlineData(0.5, 100, 50.00)]
    public void CalculateCO2eq_WithVariousInputs_ReturnsExpectedResults(
        decimal quantity, 
        decimal emissionFactor, 
        decimal expected)
    {
        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_RoundingUp_WorksCorrectly()
    {
        // Arrange
        decimal quantity = 10m;
        decimal emissionFactor = 1.555m;
        decimal expected = 15.55m; // 10 * 1.555 = 15.55

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_RoundingDown_WorksCorrectly()
    {
        // Arrange
        decimal quantity = 10m;
        decimal emissionFactor = 1.554m;
        decimal expected = 15.54m; // 10 * 1.554 = 15.54

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }

    [Fact]
    public void CalculateCO2eq_WithMidpointRounding_RoundsToEven()
    {
        // Arrange - Testing banker's rounding (round to even)
        decimal quantity = 10m;
        decimal emissionFactor = 1.5555m;
        decimal expected = 15.56m; // 10 * 1.5555 = 15.555, rounds to 15.56 (to even)

        // Act
        var result = _calculationService.CalculateCO2eq(quantity, emissionFactor);

        // Assert
        Assert.Equal(expected, result);
    }
}
