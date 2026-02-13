using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data.SeedData;

namespace GHGEmissions.Infrastructure.Data;

public class ApplicationDbContext : IdentityDbContext<User, IdentityRole<int>, int>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSet properties for all entities
    public DbSet<Scope> Scopes { get; set; }
    public DbSet<Category> Categories { get; set; }
    public DbSet<EmissionSource> EmissionSources { get; set; }
    public DbSet<Fuel> Fuels { get; set; }
    public DbSet<Unit> Units { get; set; }
    public DbSet<DataSource> DataSources { get; set; }
    public DbSet<Activity> Activities { get; set; }
    public DbSet<Emission> Emissions { get; set; }
    public DbSet<Attachment> Attachments { get; set; }
    public DbSet<Verification> Verifications { get; set; }
    public DbSet<Report> Reports { get; set; }
    public DbSet<AuditLog> AuditLogs { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Apply entity configurations from separate configuration files
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        // Seed roles
        RoleSeedData.SeedRoles(modelBuilder);
        
        // Seed sample data
        SampleDataSeeder.SeedSampleData(modelBuilder);
    }
}
