namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for AuditLog entity
/// </summary>
public class AuditLogDto
{
    public int LogId { get; set; }
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string TableAffected { get; set; } = string.Empty;
    public int RecordId { get; set; }
    public string? ChangesBefore { get; set; }
    public string? ChangesAfter { get; set; }
    public DateTime Timestamp { get; set; }
}
