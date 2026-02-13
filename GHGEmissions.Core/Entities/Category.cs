namespace GHGEmissions.Core.Entities;

public class Category
{
    public int CategoryId { get; set; }
    public int ScopeId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? Icon { get; set; }
    public int DisplayOrder { get; set; } = 0;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Scope Scope { get; set; } = null!;
    public ICollection<EmissionSource> EmissionSources { get; set; } = new List<EmissionSource>();
}
