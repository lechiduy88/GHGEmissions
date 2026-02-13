namespace GHGEmissions.Core.Entities;

public class Activity
{
    public int ActivityId { get; set; }
    public int SourceId { get; set; }
    public int FuelId { get; set; }
    public decimal Quantity { get; set; }
    public string Unit { get; set; } = string.Empty;
    public string EquipmentName { get; set; } = string.Empty;
    public string Location { get; set; } = string.Empty; // VPIC1 or VPIC1-X
    public int DataSourceId { get; set; }
    public DateTime Period { get; set; }
    public string InputMode { get; set; } = string.Empty;
    public bool IsYearlyTotal { get; set; } = false;
    public int CreatedBy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public EmissionSource Source { get; set; } = null!;
    public Fuel Fuel { get; set; } = null!;
    public DataSource DataSource { get; set; } = null!;
    public User Creator { get; set; } = null!;
    public ICollection<Emission> Emissions { get; set; } = new List<Emission>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<Verification> Verifications { get; set; } = new List<Verification>();
}
