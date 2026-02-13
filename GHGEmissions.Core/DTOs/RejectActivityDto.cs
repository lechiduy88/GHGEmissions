using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

/// <summary>
/// DTO for rejecting an activity
/// </summary>
public class RejectActivityDto
{
    /// <summary>
    /// Rejection reason (mandatory)
    /// </summary>
    [Required(ErrorMessage = "Lý do từ chối là bắt buộc")]
    [MinLength(10, ErrorMessage = "Lý do từ chối phải có ít nhất 10 ký tự")]
    [MaxLength(1000, ErrorMessage = "Lý do từ chối không được vượt quá 1000 ký tự")]
    public string Reason { get; set; } = string.Empty;
}
