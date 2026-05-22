using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Infrastructure.Data;

/// <summary>
/// Application Database Context
/// Scaffolded from database GHGEmissions2
/// </summary>
public partial class ApplicationDbContext : DbContext, IApplicationDbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // Main tables
    public virtual DbSet<Activity> Activities { get; set; }
    public virtual DbSet<EmissionCategory> EmissionCategories { get; set; }
    public virtual DbSet<Fuel> Fuels { get; set; }
    public virtual DbSet<Location> Locations { get; set; }
    public virtual DbSet<DataSource> DataSources { get; set; }
    public virtual DbSet<Report> Reports { get; set; }
    public virtual DbSet<AuditLog> AuditLogs { get; set; }
    public virtual DbSet<Attachment> Attachments { get; set; }
    
    // Identity tables
    public virtual DbSet<User> Users { get; set; }
    public virtual DbSet<Role> Roles { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.UseCollation("Vietnamese_CI_AS");

        // Activity configuration
        modelBuilder.Entity<Activity>(entity =>
        {
            entity.HasKey(e => e.ActivityId);
            
            entity.HasIndex(e => e.CategoryId, "IX_Activities_CategoryId");
            entity.HasIndex(e => e.CO2eq, "IX_Activities_CO2eq");
            entity.HasIndex(e => e.CreatedBy, "IX_Activities_CreatedBy");
            entity.HasIndex(e => e.DataSourceId, "IX_Activities_DataSourceId");
            entity.HasIndex(e => e.FuelId, "IX_Activities_FuelId");
            entity.HasIndex(e => e.LocationId, "IX_Activities_LocationId");
            entity.HasIndex(e => new { e.CategoryId, e.FuelId }, "IX_Activities_CategoryId_FuelId");
            entity.HasIndex(e => new { e.Year, e.Month }, "IX_Activities_Year_Month");

            entity.Property(e => e.CalculationMethod).HasMaxLength(200);
            entity.Property(e => e.CO2eq)
                .HasColumnType("decimal(18, 6)")
                .HasColumnName("CO2eq");
            entity.Property(e => e.EquipmentName).HasMaxLength(300);
            entity.Property(e => e.SourceName).HasMaxLength(200);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");

            entity.HasOne(d => d.CreatedByNavigation)
                .WithMany(p => p.Activities)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.UpdatedByNavigation)
                .WithMany()
                .HasForeignKey(d => d.UpdatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.DataSource)
                .WithMany(p => p.Activities)
                .HasForeignKey(d => d.DataSourceId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Fuel)
                .WithMany(p => p.Activities)
                .HasForeignKey(d => d.FuelId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.EmissionCategory)
                .WithMany(p => p.Activities)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Location)
                .WithMany(p => p.Activities)
                .HasForeignKey(d => d.LocationId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // EmissionCategory configuration
        modelBuilder.Entity<EmissionCategory>(entity =>
        {
            entity.HasKey(e => e.CategoryId);
            entity.ToTable("EmissionCategories");

            entity.Property(e => e.CategoryName).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.ScopeName).HasMaxLength(50);
        });

        // Fuel configuration
        modelBuilder.Entity<Fuel>(entity =>
        {
            entity.HasKey(e => e.FuelId);
            
            entity.Property(e => e.EmissionFactor).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.FuelName).HasMaxLength(200);
            entity.Property(e => e.SourceReference).HasMaxLength(500);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        // Location configuration
        modelBuilder.Entity<Location>(entity =>
        {
            entity.HasKey(e => e.LocationId);
            
            entity.HasIndex(e => e.LocationCode, "IX_Locations_LocationCode");
            entity.HasIndex(e => e.LocationCode, "UQ__Location__DDB144D59B54B967").IsUnique();

            entity.Property(e => e.Address).HasMaxLength(500);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.LocationCode).HasMaxLength(50);
            entity.Property(e => e.LocationName).HasMaxLength(200);
        });

        // DataSource configuration
        modelBuilder.Entity<DataSource>(entity =>
        {
            entity.HasKey(e => e.DataSourceId);
            
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ReliabilityLevel).HasMaxLength(20);
            entity.Property(e => e.SourceName).HasMaxLength(100);
        });

        // Report configuration
        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasKey(e => e.ReportId);
            
            entity.HasIndex(e => e.GeneratedBy, "IX_Reports_GeneratedBy");
            entity.HasIndex(e => e.Period, "IX_Reports_Period");

            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.Format).HasMaxLength(20);
            entity.Property(e => e.Period).HasMaxLength(50);
            entity.Property(e => e.Scope).HasMaxLength(10);
            entity.Property(e => e.Title).HasMaxLength(300);

            entity.HasOne(d => d.GeneratedByNavigation)
                .WithMany(p => p.Reports)
                .HasForeignKey(d => d.GeneratedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // AuditLog configuration
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.LogId);
            
            entity.HasIndex(e => e.TableAffected, "IX_AuditLogs_TableAffected");
            entity.HasIndex(e => new { e.TableAffected, e.RecordId }, "IX_AuditLogs_TableAffected_RecordId");
            entity.HasIndex(e => e.Timestamp, "IX_AuditLogs_Timestamp");
            entity.HasIndex(e => e.UserId, "IX_AuditLogs_UserId");

            entity.Property(e => e.Action).HasMaxLength(50);
            entity.Property(e => e.TableAffected).HasMaxLength(100);

            entity.HasOne(d => d.User)
                .WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // Attachment configuration
        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.HasKey(e => e.AttachmentId);
            
            entity.HasIndex(e => e.ActivityId, "IX_Attachments_ActivityId");
            entity.HasIndex(e => e.UploadedBy, "IX_Attachments_UploadedBy");
            entity.HasIndex(e => e.UploadedAt, "IX_Attachments_UploadedAt");

            entity.Property(e => e.FileName).HasMaxLength(500);
            entity.Property(e => e.FilePath).HasMaxLength(1000);

            entity.HasOne(d => d.Activity)
                .WithMany()
                .HasForeignKey(d => d.ActivityId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(d => d.UploadedByNavigation)
                .WithMany()
                .HasForeignKey(d => d.UploadedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        // User configuration (AspNetUsers)
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("AspNetUsers");
            
            entity.HasIndex(e => e.Email, "IX_AspNetUsers_Email");
            entity.HasIndex(e => e.RoleId, "IX_AspNetUsers_RoleId");
            entity.HasIndex(e => e.UserName, "IX_AspNetUsers_UserName").IsUnique();

            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasOne(d => d.Role)
                .WithMany(p => p.Users)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Role configuration (AspNetRoles)
        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.ToTable("AspNetRoles");
            
            entity.HasIndex(e => e.Name, "IX_AspNetRoles_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(256);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
