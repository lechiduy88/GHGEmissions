namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for Scope entity
/// </summary>
public class ScopeDto
{
    public int ScopeId { get; set; }
    public string ScopeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAt { get; set; }
}
