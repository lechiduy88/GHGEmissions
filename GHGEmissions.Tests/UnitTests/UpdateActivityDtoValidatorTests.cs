using FluentValidation.TestHelper;
using GHGEmissions.Application.Validators;
using GHGEmissions.Core.DTOs;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class UpdateActivityDtoValidatorTests
{
    private readonly UpdateActivityDtoValidator _validator;

    public UpdateActivityDtoValidatorTests()
    {
        _validator = new UpdateActivityDtoValidator();
    }

    [Fact]
    public void Should_Have_Error_When_SourceId_Is_Zero()
    {
        // Arrange
        var dto = new UpdateActivityDto { SourceId = 0 };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.SourceId)
            .WithErrorMessage("SourceId phải lớn hơn 0");
    }

    [Fact]
    public void Should_Have_Error_When_Quantity_Is_Zero()
    {
        // Arrange
        var dto = new UpdateActivityDto { Quantity = 0 };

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
        var dto = new UpdateActivityDto { Quantity = -5.5m };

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
        var dto = new UpdateActivityDto
        {
            SourceId = 1,
            FuelId = 1,
            Quantity = 50.25m,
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
        var dto = new UpdateActivityDto { EquipmentName = "" };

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
        var dto = new UpdateActivityDto { EquipmentName = new string('B', 201) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.EquipmentName)
            .WithErrorMessage("Tên thiết bị không được vượt quá 200 ký tự");
    }

    [Fact]
    public void Should_Have_Error_When_Period_Is_In_Future()
    {
        // Arrange
        var dto = new UpdateActivityDto { Period = DateTime.Now.AddDays(10) };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.Period)
            .WithErrorMessage("Kỳ báo cáo không được là ngày trong tương lai");
    }

    [Theory]
    [InlineData("yearly")]
    [InlineData("monthly")]
    public void Should_Not_Have_Error_When_InputMode_Is_Valid(string inputMode)
    {
        // Arrange
        var dto = new UpdateActivityDto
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
    public void Should_Have_Error_When_InputMode_Is_Invalid()
    {
        // Arrange
        var dto = new UpdateActivityDto { InputMode = "weekly" };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldHaveValidationErrorFor(x => x.InputMode)
            .WithErrorMessage("Chế độ nhập liệu phải là 'yearly' hoặc 'monthly'");
    }

    [Fact]
    public void Should_Pass_Validation_When_All_Fields_Are_Valid()
    {
        // Arrange
        var dto = new UpdateActivityDto
        {
            SourceId = 2,
            FuelId = 3,
            Quantity = 200.5m,
            EquipmentName = "Máy phát điện số 2",
            DataSourceId = 1,
            Period = DateTime.Now.AddMonths(-1),
            InputMode = "yearly",
            IsYearlyTotal = true
        };

        // Act
        var result = _validator.TestValidate(dto);

        // Assert
        result.ShouldNotHaveAnyValidationErrors();
    }
}
