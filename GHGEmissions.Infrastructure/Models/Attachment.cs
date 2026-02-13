using System;
using System.Collections.Generic;

namespace GHGEmissions.Infrastructure.Models;

public partial class Attachment
{
    public int AttachmentId { get; set; }

    public int ActivityId { get; set; }

    public string FilePath { get; set; } = null!;

    public string FileName { get; set; } = null!;

    public long FileSize { get; set; }

    public string FileType { get; set; } = null!;

    public int UploadedBy { get; set; }

    public DateTime UploadedAt { get; set; }

    public virtual Activity Activity { get; set; } = null!;

    public virtual User UploadedByNavigation { get; set; } = null!;
}
