namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for EmissionSource entity
/// </summary>
public class EmissionSourceDto
{
    public int SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string ScopeName { get; set; } = string.Empty;
    public string? Description { get; set; }
}
