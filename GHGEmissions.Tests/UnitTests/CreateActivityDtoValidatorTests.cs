using FluentValidation.TestHelper;
using GHGEmissions.Application.Validators;
using GHGEmissions.Core.DTOs;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class CreateActivityDtoValidatorTests
{
    private readonly CreateActivityDtoValidator _validator;

    public CreateActivityDtoValidatorTests()
    {
        _validator = new CreateActivityDtoValidator();
    }

    [Fact]
    public void Should_Have_Error_When_SourceId_Is_Zero()
    {
        // Arrange
        var dto = new CreateActivityDto { SourceId = 0 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SourceId)
            .WithErrorMessage("SourceId phải lớn hơn 0");
    }

    [Fact]
    public void Should_Have_Error_When_SourceId_Is_Negative()
    {
        // Arrange
        var dto = new CreateActivityDto { SourceId = -1 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SourceId);
    }

    [Fact]
    public void Should_Not_Have_Error_When_SourceId_Is_Positive()
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.Now.AddDays(-1),
            InputMode = "monthly"
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.SourceId);
    }

    [Fact]
    public void Should_Have_Error_When_FuelId_Is_Zero()
    {
        // Arrange
        var dto = new CreateActivityDto { FuelId = 0 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.FuelId)
            .WithErrorMessage("FuelId phải lớn hơn 0");
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Zero()
    {
        // Arrange
        var dto = new CreateActivityDto { Quantity = 0 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Quantity)
            .WithErrorMessage("Số lượng phải lớn hơn 0");
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Negative()
    {
        // Arrange
        var dto = new CreateActivityDto { Quantity = -10.5m };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Quantity)
            .WithErrorMessage("Số lượng phải lớn hơn 0");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Quantity_Is_Positive()
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100.5m,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.Now.AddDays(-1),
            InputMode = "monthly"
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Quantity);
    }

    [Fact]
    public void Should_Have_Error_When_EquipmentName_Is_Empty()
    {
        // Arrange
        var dto = new CreateActivityDto { EquipmentName = "" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EquipmentName)
            .WithErrorMessage("Thiết bị/Hoạt động là bắt buộc");
    }

    [Fact]
    public void Should_Have_Error_When_EquipmentName_Exceeds_MaxLength()
    {
        // Arrange
        var dto = new CreateActivityDto { EquipmentName = new string('A', 201) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EquipmentName)
            .WithErrorMessage("Tên thiết bị không được vượt quá 200 ký tự");
    }

    [Fact]
    public void Should_Not_Have_Error_When_EquipmentName_Is_Valid()
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Lò hơi số 1",
            DataSourceId = 1,
            Period = DateTime.Now.AddDays(-1),
            InputMode = "monthly"
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.EquipmentName);
    }

    [Fact]
    public void Should_Have_Error_When_DataSourceId_Is_Zero()
    {
        // Arrange
        var dto = new CreateActivityDto { DataSourceId = 0 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.DataSourceId)
            .WithErrorMessage("DataSourceId phải lớn hơn 0");
    }

    [Fact]
    public void Should_Have_Error_When_Period_Is_In_Future()
    {
        // Arrange
        var dto = new CreateActivityDto { Period = DateTime.Now.AddDays(1) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Period)
            .WithErrorMessage("Kỳ báo cáo không được là ngày trong tương lai");
    }

    [Fact]
    public void Should_Not_Have_Error_When_Period_Is_Today()
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.Now,
            InputMode = "monthly"
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.Period);
    }

    [Fact]
    public void Should_Have_Error_When_InputMode_Is_Empty()
    {
        // Arrange
        var dto = new CreateActivityDto { InputMode = "" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.InputMode)
            .WithErrorMessage("Chế độ nhập liệu là bắt buộc");
    }

    [Fact]
    public void Should_Have_Error_When_InputMode_Is_Invalid()
    {
        // Arrange
        var dto = new CreateActivityDto { InputMode = "invalid" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.InputMode)
            .WithErrorMessage("Chế độ nhập liệu phải là 'yearly' hoặc 'monthly'");
    }

    [Theory]
    [InlineData("yearly")]
    [InlineData("monthly")]
    public void Should_Not_Have_Error_When_InputMode_Is_Valid(string inputMode)
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 100,
            EquipmentName = "Test Equipment",
            DataSourceId = 1,
            Period = DateTime.Now.AddDays(-1),
            InputMode = inputMode
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveValidationErrorFor(x => x.InputMode);
    }

    [Fact]
    public void Should_Pass_Validation_When_All_Fields_Are_Valid()
    {
        // Arrange
        var dto = new CreateActivityDto
        {
            SourceId = 1,
            FuelId = 2,
            Quantity = 150.75m,
            EquipmentName = "Lò hơi số 1",
            DataSourceId = 3,
            Period = DateTime.Now.AddDays(-5),
            InputMode = "monthly",
            IsYearlyTotal = false
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
