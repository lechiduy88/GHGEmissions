using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using GHGEmissions.Infrastructure.Data;

namespace GHGEmissions.Infrastructure.Repositories;

/// <summary>
/// Repository implementation for Verification entity
/// </summary>
public class VerificationRepository : Repository<Verification>, IVerificationRepository
{
    public VerificationRepository(ApplicationDbContext context) : base(context)
    {
    }

    /// <summary>
    /// Get verifications by activity
    /// </summary>
    public async Task<IEnumerable<Verification>> GetByActivityAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(v => v.Verifier)
            .Where(v => v.ActivityId == activityId)
            .OrderByDescending(v => v.VerificationDate)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get verifications by verifier
    /// </summary>
    public async Task<IEnumerable<Verification>> GetByVerifierAsync(int verifierId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(v => v.Activity)
            .Where(v => v.VerifiedBy == verifierId)
            .OrderByDescending(v => v.VerificationDate)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get verifications by status
    /// </summary>
    public async Task<IEnumerable<Verification>> GetByStatusAsync(string status, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(v => v.Activity)
            .Include(v => v.Verifier)
            .Where(v => v.Status == status)
            .OrderByDescending(v => v.VerificationDate)
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Get latest verification for activity
    /// </summary>
    public async Task<Verification?> GetLatestByActivityAsync(int activityId, CancellationToken cancellationToken = default)
    {
        return await _dbSet
            .Include(v => v.Verifier)
            .Where(v => v.ActivityId == activityId)
            .OrderByDescending(v => v.VerificationDate)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
