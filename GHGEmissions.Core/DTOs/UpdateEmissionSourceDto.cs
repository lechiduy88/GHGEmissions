using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for updating an existing EmissionSource
/// </summary>
public class UpdateEmissionSourceDto
{
    [Required(ErrorMessage = "Tên nguồn phát thải là bắt buộc")]
    [StringLength(200, ErrorMessage = "Tên nguồn phát thải không được vượt quá 200 ký tự")]
    public string SourceName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phạm vi là bắt buộc")]
    [RegularExpression("^[1-3]$", ErrorMessage = "Phạm vi phải là 1, 2 hoặc 3")]
    public string Scope { get; set; } = string.Empty;

    [Required(ErrorMessage = "Danh mục là bắt buộc")]
    public int CategoryId { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự")]
    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;
}
