namespace GHGEmissions.Core.DTOs;

public class AttachmentDto
{
    public int AttachmentId { get; set; }
    public int ActivityId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileType { get; set; } = string.Empty;
    public int UploadedBy { get; set; }
    public string UploadedByName { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; }
}
