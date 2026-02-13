using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for creating a new category
/// </summary>
public class CreateCategoryDto
{
    [Required(ErrorMessage = "Tên danh mục là bắt buộc")]
    [StringLength(100, ErrorMessage = "Tên danh mục không được vượt quá 100 ký tự")]
    public string CategoryName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phạm vi là bắt buộc")]
    public int ScopeId { get; set; }

    [StringLength(500, ErrorMessage = "Mô tả không được vượt quá 500 ký tự")]
    public string? Description { get; set; }

    [StringLength(50, ErrorMessage = "Icon không được vượt quá 50 ký tự")]
    public string? Icon { get; set; }

    public int DisplayOrder { get; set; } = 0;

    public bool IsActive { get; set; } = true;
}
