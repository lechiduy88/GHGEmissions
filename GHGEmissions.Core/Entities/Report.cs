namespace GHGEmissions.Core.Entities;

public class Report
{
    public int ReportId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Period { get; set; } = string.Empty;
    public string? Scope { get; set; }
    public int GeneratedBy { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string Format { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User Generator { get; set; } = null!;
}
