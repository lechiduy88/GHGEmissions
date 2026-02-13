namespace GHGEmissions.Core.Entities;

public class Verification
{
    public int VerificationId { get; set; }
    public int ActivityId { get; set; }
    public int VerifiedBy { get; set; }
    public DateTime VerificationDate { get; set; } = DateTime.UtcNow;
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Activity Activity { get; set; } = null!;
    public User Verifier { get; set; } = null!;
}
