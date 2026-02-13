using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Attachment entity
/// </summary>
public interface IAttachmentRepository : IRepository<Attachment>
{
    /// <summary>
    /// Get attachments by activity
    /// </summary>
    Task<IEnumerable<Attachment>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get attachments by user
    /// </summary>
    Task<IEnumerable<Attachment>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get attachments by file type
    /// </summary>
    Task<IEnumerable<Attachment>> GetByFileTypeAsync(string fileType, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Delete attachments by activity
    /// </summary>
    Task DeleteByActivityAsync(int activityId, CancellationToken cancellationToken = default);
}
