using System;

namespace GHGEmissions.Core.Entities;

/// <summary>
/// AuditLog entity - represents audit logs
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class AuditLog
{
    public int LogId { get; set; }

    public int UserId { get; set; }

    public string Action { get; set; } = null!;

    public string? TableAffected { get; set; }

    public int? RecordId { get; set; }

    public string? ChangesBefore { get; set; }
    public string? ChangesAfter { get; set; }

    public DateTime Timestamp { get; set; }

    // Navigation properties
    public virtual User User { get; set; } = null!;
}
