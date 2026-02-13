using Microsoft.AspNetCore.Identity;

namespace GHGEmissions.Core.Entities;

public class User : IdentityUser<int>
{
    // Additional properties beyond IdentityUser
    public string FullName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public ICollection<Activity> Activities { get; set; } = new List<Activity>();
    public ICollection<Emission> VerifiedEmissions { get; set; } = new List<Emission>();
    public ICollection<Attachment> Attachments { get; set; } = new List<Attachment>();
    public ICollection<Verification> Verifications { get; set; } = new List<Verification>();
    public ICollection<Report> Reports { get; set; } = new List<Report>();
    public ICollection<AuditLog> AuditLogs { get; set; } = new List<AuditLog>();
}
