using GHGEmissions.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Core.Interfaces;

/// <summary>
/// Interface for Application Database Context
/// </summary>
public interface IApplicationDbContext
{
    DbSet<Activity> Activities { get; set; }
    DbSet<EmissionCategory> EmissionCategories { get; set; }
    DbSet<Fuel> Fuels { get; set; }
    DbSet<Location> Locations { get; set; }
    DbSet<DataSource> DataSources { get; set; }
    DbSet<Report> Reports { get; set; }
    DbSet<AuditLog> AuditLogs { get; set; }
    DbSet<User> Users { get; set; }
    DbSet<Role> Roles { get; set; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}