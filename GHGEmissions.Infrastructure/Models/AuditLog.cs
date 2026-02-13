using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class AuditLog
{
    public int LogId { get; set; }

    public int UserId { get; set; }

    public string Action { get; set; } = null!;

    public string TableAffected { get; set; } = null!;

    public int RecordId { get; set; }

    public string? ChangesBefore { get; set; }

    public string? ChangesAfter { get; set; }

    public DateTime Timestamp { get; set; }

    public virtual User User { get; set; } = null!;
}
