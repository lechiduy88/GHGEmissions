using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

public class UpdateActivityDto
{
    [Required(ErrorMessage = "Tên nguồn phát thải là bắt buộc")]
    [StringLength(200, ErrorMessage = "Tên nguồn phát thải không được vượt quá 200 ký tự")]
    public string SourceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "CategoryId là bắt buộc")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "FuelId là bắt buộc")]
    public int FuelId { get; set; }

    [Required(ErrorMessage = "Số lượng là bắt buộc")]
    [Range(0.01, double.MaxValue, ErrorMessage = "Số lượng phải lớn hơn 0")]
    public decimal Quantity { get; set; }

    [Required(ErrorMessage = "Thiết bị/Hoạt động là bắt buộc")]
    [StringLength(300, ErrorMessage = "Tên thiết bị không được vượt quá 300 ký tự")]
    public string EquipmentName { get; set; } = string.Empty;

    [Required(ErrorMessage = "DataSourceId là bắt buộc")]
    public int DataSourceId { get; set; }

    [Required(ErrorMessage = "Năm là bắt buộc")]
    [Range(2000, 2100, ErrorMessage = "Năm phải từ 2000 đến 2100")]
    public int Year { get; set; }

    [Required(ErrorMessage = "Tháng là bắt buộc")]
    [Range(1, 12, ErrorMessage = "Tháng phải từ 1 đến 12")]
    public int Month { get; set; }

    public int? LocationId { get; set; }
    
    // Fire Extinguisher specific fields (GHG-1-12) - only for calculation, not stored in DB
    public int? TotalBottles { get; set; }
    public int? UsedBottles { get; set; }
    
    // Wastewater specific fields (GHG-1-09) - only for calculation, not stored in DB
    public int? NvKhongKTX { get; set; }
    public int? NvOKTX { get; set; }
    public int? NgayLamViec { get; set; }
    public int? NgayOKTX { get; set; }
    
    public List<AttachmentInfo>? Attachments { get; set; }
}
