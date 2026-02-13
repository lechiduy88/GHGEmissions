namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for Category entity
/// </summary>
public class CategoryDto
{
    public int CategoryId { get; set; }
    public int ScopeId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
