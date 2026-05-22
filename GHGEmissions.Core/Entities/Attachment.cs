namespace GHGEmissions.Core.Entities;

/// <summary>
/// Attachment entity for storing uploaded files (Excel, PDF, etc.)
/// </summary>
public class Attachment
{
    public int AttachmentId { get; set; }
    public int ActivityId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public DateTime UploadedAt { get; set; }
    public int UploadedBy { get; set; }
    
    // Navigation properties
    public virtual Activity? Activity { get; set; }
    public virtual User? UploadedByNavigation { get; set; }
}
