using GHGEmissions.Core.Entities;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Repository interface for AuditLog entity
/// </summary>
public interface IAuditLogRepository : IRepository<AuditLog>
{
    /// <summary>
    /// Get audit logs by user
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByUserAsync(int userId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get audit logs by action
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByActionAsync(string action, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get audit logs by table
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByTableAsync(string tableName, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get audit logs by record
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByRecordAsync(string tableName, int recordId, CancellationToken cancellationToken = default);
    
    /// <summary>
    /// Get audit logs by date range
    /// </summary>
    Task<IEnumerable<AuditLog>> GetByDateRangeAsync(DateTime from, DateTime to, CancellationToken cancellationToken = default);
}
