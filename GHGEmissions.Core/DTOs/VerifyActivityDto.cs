using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for verifying an activity
/// </summary>
public class VerifyActivityDto
{
    /// <summary>
    /// Optional notes from the verifier
    /// </summary>
    [MaxLength(1000)]
    public string? Notes { get; set; }
}
