namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for verification information
/// </summary>
public class VerificationDto
{
    public int VerificationId { get; set; }
    public int ActivityId { get; set; }
    public int VerifiedBy { get; set; }
    public string VerifierName { get; set; } = string.Empty;
    public DateTime VerificationDate { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Notes { get; set; }
}
