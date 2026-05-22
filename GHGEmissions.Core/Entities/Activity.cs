using System;
using System.Collections.Generic;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// Activity entity - represents emission activities
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class Activity
{
    public int ActivityId { get; set; }

    public string SourceName { get; set; } = null!;

    public int CategoryId { get; set; }

    public int FuelId { get; set; }

    public decimal Quantity { get; set; }

    public string EquipmentName { get; set; } = null!;

    public int DataSourceId { get; set; }

    public int CreatedBy { get; set; }

    public int Year { get; set; }

    public int Month { get; set; }

    public decimal? CO2eq { get; set; }

    public string? CalculationMethod { get; set; }

    public string? AttachmentsJson { get; set; }

    public int? LocationId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public int? UpdatedBy { get; set; }

    // Navigation properties
    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual User? UpdatedByNavigation { get; set; }

    public virtual DataSource DataSource { get; set; } = null!;

    public virtual Fuel Fuel { get; set; } = null!;

    public virtual Location? Location { get; set; }

    public virtual EmissionCategory EmissionCategory { get; set; } = null!;
    
    public virtual ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
}
