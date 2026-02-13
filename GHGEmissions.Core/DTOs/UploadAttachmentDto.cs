using Microsoft.AspNetCore.Http;
using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

public class UploadAttachmentDto
{
    [Required(ErrorMessage = "File là bắt buộc")]
    public IFormFile File { get; set; } = null!;
}
