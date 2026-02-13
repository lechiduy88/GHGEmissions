namespace GHGEmissions.Core.Entities;

public class AuditLog
{
    public int LogId { get; set; }
    public int UserId { get; set; }
    public string Action { get; set; } = string.Empty;
    public string TableAffected { get; set; } = string.Empty;
    public int RecordId { get; set; }
    public string? ChangesBefore { get; set; }
    public string? ChangesAfter { get; set; }
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public User User { get; set; } = null!;
}
