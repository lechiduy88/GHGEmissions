using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Attachment entity
/// </summary>
public class AttachmentRepository : Repository<Attachment>, IAttachmentRepository
{
    public AttachmentRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get attachments by activity
    /// </summary>
    public async Task<IEnumerable<Attachment>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Uploader)
            .Where(a => a.ActivityId == activityId)
            .OrderByDescending(a => a.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get attachments by user
    /// </summary>
    public async Task<IEnumerable<Attachment>> GetByUserAsync(int userId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Activity)
            .Where(a => a.UploadedBy == userId)
            .OrderByDescending(a => a.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get attachments by file type
    /// </summary>
    public async Task<IEnumerable<Attachment>> GetByFileTypeAsync(string fileType, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(a => a.Activity)
            .Where(a => a.FileType == fileType)
            .OrderByDescending(a => a.UploadedAt)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Delete attachments by activity
    /// </summary>
    public async Task DeleteByActivityAsync(int activityId, CancellationToken cancellationToken = default)
    {
        var attachments = await _dbSet
            .Where(a => a.ActivityId == activityId)
            .ToListAsync(cancellationToken);
        
        if (attachments.Any())
        {
            await DeleteRangeAsync(attachments, cancellationToken);
        }
    }
}
