namespace GHGEmissions.Core.Entities;

/// <summary>
/// Report entity - represents emission reports
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class Report
{
    public int ReportId { get; set; }

    public string Title { get; set; } = null!;

    public string Period { get; set; } = null!;

    public string? Scope { get; set; }

    public int GeneratedBy { get; set; }

    public string FilePath { get; set; } = null!;

    public string Format { get; set; } = null!;

    // Navigation properties
    public virtual User GeneratedByNavigation { get; set; } = null!;
}
