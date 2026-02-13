using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

public class CreateActivityDto
{
    [Required(ErrorMessage = "SourceId là bắt buộc")]
    public int SourceId { get; set; }

    [Required(ErrorMessage = "FuelId là bắt buộc")]
    public int FuelId { get; set; }

    [Required(ErrorMessage = "Số lượng là bắt buộc")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessage = "Thiết bị/Hoạt động là bắt buộc")]
    [StringLength(200, ErrorMessage = "Tên thiết bị không được vượt quá 200 ký tự")]
    public string EquipmentName { get; set; } = string.Empty;

    [Required(ErrorMessage = "DataSourceId là bắt buộc")]
    public int DataSourceId { get; set; }

    [Required(ErrorMessage = "Kỳ báo cáo là bắt buộc")]
    public DateTime Period { get; set; }

    [Required(ErrorMessage = "Chế độ nhập liệu là bắt buộc")]
    [RegularExpression("^(yearly|monthly)$", ErrorMessage = "Chế độ nhập liệu phải là 'yearly' hoặc 'monthly'")]
    public string InputMode { get; set; } = string.Empty;

    public bool IsYearlyTotal { get; set; } = false;
}
