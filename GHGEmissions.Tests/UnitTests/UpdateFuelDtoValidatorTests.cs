using FluentValidation.TestHelper;
using GHGEmissions.Application.Validators;
using GHGEmissions.Core.DTOs;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class UpdateFuelDtoValidatorTests
{
    private readonly UpdateFuelDtoValidator _validator;

    public UpdateFuelDtoValidatorTests()
    {
        _validator = new UpdateFuelDtoValidator();
    }

    [Fact]
    public void Should_Have_Error_When_FuelName_Is_Empty()
    {
        // Arrange
        var dto = new UpdateFuelDto { FuelName = "" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FuelName)
            .WithErrorMessage("Tên nhiên liệu là bắt buộc");
    }

    [Fact]
    public void Should_Have_Error_When_FuelName_Exceeds_MaxLength()
    {
        // Arrange
        var dto = new UpdateFuelDto { FuelName = new string('a', 201) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FuelName)
            .WithErrorMessage("Tên nhiên liệu không được vượt quá 200 ký tự");
    }

    [Fact]
    public void Should_Have_Error_When_Unit_Is_Empty()
    {
        // Arrange
        var dto = new UpdateFuelDto { Unit = "" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Unit)
            .WithErrorMessage("Đơn vị là bắt buộc");
    }

    [Fact]
    public void Should_Have_Error_When_Unit_Exceeds_MaxLength()
    {
        // Arrange
        var dto = new UpdateFuelDto { Unit = new string('a', 51) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Unit)
            .WithErrorMessage("Đơn vị không được vượt quá 50 ký tự");
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-0.5)]
    public void Should_Have_Error_When_EmissionFactor_Is_Not_Positive(decimal emissionFactor)
    {
        // Arrange
        var dto = new UpdateFuelDto { EmissionFactor = emissionFactor };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EmissionFactor)
            .WithErrorMessage("Hệ số phát thải phải là số dương");
    }

    [Theory]
    [InlineData(0.0001)]
    [InlineData(1)]
    [InlineData(100.5)]
    [InlineData(999999.99)]
    public void Should_Not_Have_Error_When_EmissionFactor_Is_Positive(decimal emissionFactor)
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = emissionFactor
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EmissionFactor);
    }

    [Fact]
    public void Should_Have_Error_When_SourceReference_Exceeds_MaxLength()
    {
        // Arrange
        var dto = new UpdateFuelDto { SourceReference = new string('a', 501) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SourceReference)
            .WithErrorMessage("Nguồn tham chiếu không được vượt quá 500 ký tự");
    }

    [Fact]
    public void Should_Not_Have_Error_When_SourceReference_Is_Null()
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = 1.5m,
            SourceReference = null
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.SourceReference);
    }

    [Fact]
    public void Should_Have_Error_When_EffectiveDate_Is_In_Future()
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            EffectiveDate = DateTime.Now.AddDays(1)
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EffectiveDate)
            .WithErrorMessage("Ngày hiệu lực không được là ngày trong tương lai");
    }

    [Fact]
    public void Should_Not_Have_Error_When_EffectiveDate_Is_Today_Or_Past()
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = 1.5m,
            EffectiveDate = DateTime.Now.AddDays(-1)
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EffectiveDate);
    }

    [Fact]
    public void Should_Not_Have_Error_When_EffectiveDate_Is_Null()
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = 1.5m,
            EffectiveDate = null
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EffectiveDate);
    }

    [Fact]
    public void Should_Pass_Validation_When_All_Required_Fields_Are_Valid()
    {
        // Arrange
        var dto = new UpdateFuelDto
        {
            FuelName = "Diesel",
            Unit = "lít",
            EmissionFactor = 2.68m,
            SourceReference = "IPCC 2006",
            EffectiveDate = DateTime.Now.AddDays(-30),
            IsActive = true
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
