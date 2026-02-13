using FluentValidation;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Application.Validators;

public class CreateActivityDtoValidator : AbstractValidator<CreateActivityDto>
{
    public CreateActivityDtoValidator()
    {
        RuleFor(x => x.SourceId)
            .GreaterThan(0)
            .WithMessage("SourceId phải lớn hơn 0");

        RuleFor(x => x.FuelId)
            .GreaterThan(0)
            .WithMessage("FuelId phải lớn hơn 0");

        RuleFor(x => x.Quantity)
            .GreaterThan(0)
            .WithMessage("Số lượng phải lớn hơn 0");

        RuleFor(x => x.EquipmentName)
            .NotEmpty()
            .WithMessage("Thiết bị/Hoạt động là bắt buộc")
            .MaximumLength(200)
            .WithMessage("Tên thiết bị không được vượt quá 200 ký tự");

        RuleFor(x => x.DataSourceId)
            .GreaterThan(0)
            .WithMessage("DataSourceId phải lớn hơn 0");

        RuleFor(x => x.Period)
            .NotEmpty()
            .WithMessage("Kỳ báo cáo là bắt buộc")
            .Must(period => period.Date <= DateTime.Now.Date)
            .WithMessage("Kỳ báo cáo không được là ngày trong tương lai");

        RuleFor(x => x.InputMode)
            .NotEmpty()
            .WithMessage("Chế độ nhập liệu là bắt buộc")
            .Must(mode => mode == "yearly" || mode == "monthly")
            .WithMessage("Chế độ nhập liệu phải là 'yearly' hoặc 'monthly'");
    }
}
