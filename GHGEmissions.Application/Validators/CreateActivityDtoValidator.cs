using FluentValidation;
using GHGEmissions.Core.DTOs;

namespace GHGEmissions.Application.Validators;

public class CreateActivityDtoValidator : AbstractValidator<CreateActivityDto>
{
    public CreateActivityDtoValidator()
    {
        RuleFor(x => x.SourceName)
            .NotEmpty()
            .WithMessage("Tên nguồn phát thải là bắt buộc")
            .MaximumLength(200)
            .WithMessage("Tên nguồn phát thải không được vượt quá 200 ký tự");

        RuleFor(x => x.CategoryId)
            .GreaterThan(0)
            .WithMessage("CategoryId phải lớn hơn 0");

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

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100)
            .WithMessage("Năm phải từ 2000 đến 2100")
            .LessThanOrEqualTo(DateTime.Now.Year)
            .WithMessage("Năm không được là năm trong tương lai");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage("Tháng phải từ 1 đến 12");

        RuleFor(x => x)
            .Must(x => {
                var currentDate = DateTime.Now;
                if (x.Year < currentDate.Year) return true;
                if (x.Year == currentDate.Year && x.Month <= currentDate.Month) return true;
                return false;
            })
            .WithMessage("Tháng/Năm không được là thời điểm trong tương lai");
    }
}
