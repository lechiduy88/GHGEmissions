using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for updating an existing Fuel
/// </summary>
public class UpdateFuelDto
{
    [Required(ErrorMessage = "Tên nhiên liệu là bắt buộc")]
    [StringLength(200, ErrorMessage = "Tên nhiên liệu không được vượt quá 200 ký tự")]
    public string FuelName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Đơn vị là bắt buộc")]
    [StringLength(50, ErrorMessage = "Đơn vị không được vượt quá 50 ký tự")]
    public string Unit { get; set; } = string.Empty;

    [Required(ErrorMessage = "Hệ số phát thải là bắt buộc")]
    [Range(0.0001, double.MaxValue, ErrorMessage = "Hệ số phát thải phải là số dương")]
    public decimal EmissionFactor { get; set; }

    [StringLength(500, ErrorMessage = "Nguồn tham chiếu không được vượt quá 500 ký tự")]
    public string? SourceReference { get; set; }

    public DateTime? EffectiveDate { get; set; }

    public bool IsActive { get; set; } = true;
}
