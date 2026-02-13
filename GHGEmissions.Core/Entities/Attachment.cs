namespace GHGEmissions.Core.Entities;

public class Attachment
{
    public int AttachmentId { get; set; }
    public int ActivityId { get; set; }
    public string FilePath { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileType { get; set; } = string.Empty;
    public int UploadedBy { get; set; }
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    // Navigation properties
    public Activity Activity { get; set; } = null!;
    public User Uploader { get; set; } = null!;
}
