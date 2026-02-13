namespace GHGEmissions.Core.Entities;

public class EmissionSource
{
    public int SourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string Scope { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty; // VPIC1 or VPIC1-X
    public int CategoryId { get; set; }
    public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Category Category { get; set; } = null!;
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
