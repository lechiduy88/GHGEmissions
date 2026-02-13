using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Activity
{
    public int ActivityId { get; set; }

    public int SourceId { get; set; }

    public int FuelId { get; set; }

    public decimal Quantity { get; set; }

    public string Unit { get; set; } = null!;

    public string EquipmentName { get; set; } = null!;

    public int DataSourceId { get; set; }

    public DateTime Period { get; set; }

    public string InputMode { get; set; } = null!;

    public bool IsYearlyTotal { get; set; }

    public int CreatedBy { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public virtual ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();

    public virtual User CreatedByNavigation { get; set; } = null!;

    public virtual DataSource DataSource { get; set; } = null!;

    public virtual ICollection<Emission> Emissions { get; set; } = new List<Emission>();

    public virtual Fuel Fuel { get; set; } = null!;

    public virtual EmissionSource Source { get; set; } = null!;

    public virtual ICollection<Verification> Verifications { get; set; } = new List<Verification>();
}
