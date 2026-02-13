namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for EmissionSource entity
/// </summary>
public class EmissionSourceDto
{
    public int SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string? CategoryName { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
