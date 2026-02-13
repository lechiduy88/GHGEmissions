namespace GHGEmissions.Core.Entities;

public class DataSource
{
    public int DataSourceId { get; set; }
    public string SourceName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string ReliabilityLevel { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
}
