using FluentValidation;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Application.Validators;

public class CreateFuelDtoValidator : AbstractValidator<CreateFuelDto>
{
    public CreateFuelDtoValidator()
    {
        RuleFor(x => x.FuelName)
            .NotEmpty()
            .WithMessage("Tên nhiên liệu là bắt buộc")
            .MaximumLength(200)
            .WithMessage("Tên nhiên liệu không được vượt quá 200 ký tự");

        RuleFor(x => x.Unit)
            .NotEmpty()
            .WithMessage("Đơn vị là bắt buộc")
            .MaximumLength(50)
            .WithMessage("Đơn vị không được vượt quá 50 ký tự");

        RuleFor(x => x.EmissionFactor)
            .GreaterThan(0)
            .WithMessage("Hệ số phát thải phải là số dương");

        RuleFor(x => x.SourceReference)
            .MaximumLength(500)
            .WithMessage("Nguồn tham chiếu không được vượt quá 500 ký tự")
            .When(x => !string.IsNullOrEmpty(x.SourceReference));

        RuleFor(x => x.EffectiveDate)
            .LessThanOrEqualTo(DateTime.Now)
            .WithMessage("Ngày hiệu lực không được là ngày trong tương lai")
            .When(x => x.EffectiveDate.HasValue);
    }
}
