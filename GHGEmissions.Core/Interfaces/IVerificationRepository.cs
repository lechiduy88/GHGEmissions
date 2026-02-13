using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for Verification entity
/// </summary>
public interface IVerificationRepository : IRepository<Verification>
{
    /// <summary>
    /// Get verifications by activity
    /// </summary>
    Task<IEnumerable<Verification>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get verifications by verifier
    /// </summary>
    Task<IEnumerable<Verification>> GetByVerifierAsync(int verifierId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get verifications by status
    /// </summary>
    Task<IEnumerable<Verification>> GetByStatusAsync(string status, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get latest verification for activity
    /// </summary>
    Task<Verification?> GetLatestByActivityAsync(int activityId, CancellationToken cancellationToken = default);
}
