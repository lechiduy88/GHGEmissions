using System;
using System.Collections.Generic;
using GHGEmissions.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Infrastructure.Data;

public partial class GhgemissionsDbDevContext : DbContext
{
    public GhgemissionsDbDevContext()
    {
    }

    public GhgemissionsDbDevContext(DbContextOptions<GhgemissionsDbDevContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Activity> Activities { get; set; }

    public virtual DbSet<Attachment> Attachments { get; set; }

    public virtual DbSet<AuditLog> AuditLogs { get; set; }

    public virtual DbSet<Category> Categories { get; set; }

    public virtual DbSet<DataSource> DataSources { get; set; }

    public virtual DbSet<Emission> Emissions { get; set; }

    public virtual DbSet<EmissionSource> EmissionSources { get; set; }

    public virtual DbSet<Fuel> Fuels { get; set; }

    public virtual DbSet<Report> Reports { get; set; }

    public virtual DbSet<Scope> Scopes { get; set; }

    public virtual DbSet<Unit> Units { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<Verification> Verifications { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        => optionsBuilder.UseSqlServer("Name=ConnectionStrings:DefaultConnection");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Activity>(entity =>
        {
            entity.HasIndex(e => e.CreatedBy, "IX_Activities_CreatedBy");

            entity.HasIndex(e => e.DataSourceId, "IX_Activities_DataSourceId");

            entity.HasIndex(e => e.FuelId, "IX_Activities_FuelId");

            entity.HasIndex(e => e.Period, "IX_Activities_Period");

            entity.HasIndex(e => new { e.Period, e.FuelId }, "IX_Activities_Period_FuelId");

            entity.HasIndex(e => new { e.Period, e.SourceId }, "IX_Activities_Period_SourceId");

            entity.HasIndex(e => e.SourceId, "IX_Activities_SourceId");

            entity.HasIndex(e => new { e.SourceId, e.FuelId }, "IX_Activities_SourceId_FuelId");

            entity.Property(e => e.EquipmentName).HasMaxLength(300);
            entity.Property(e => e.InputMode).HasMaxLength(20);
            entity.Property(e => e.Quantity).HasColumnType("decimal(18, 4)");
            entity.Property(e => e.Unit).HasMaxLength(50);

            entity.HasOne(d => d.CreatedByNavigation).WithMany(p => p.Activities)
                .HasForeignKey(d => d.CreatedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.DataSource).WithMany(p => p.Activities)
                .HasForeignKey(d => d.DataSourceId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Fuel).WithMany(p => p.Activities)
                .HasForeignKey(d => d.FuelId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Source).WithMany(p => p.Activities)
                .HasForeignKey(d => d.SourceId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Attachment>(entity =>
        {
            entity.HasIndex(e => e.ActivityId, "IX_Attachments_ActivityId");

            entity.HasIndex(e => e.UploadedBy, "IX_Attachments_UploadedBy");

            entity.Property(e => e.FileName).HasMaxLength(300);
            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.FileType).HasMaxLength(50);

            entity.HasOne(d => d.Activity).WithMany(p => p.Attachments).HasForeignKey(d => d.ActivityId);

            entity.HasOne(d => d.UploadedByNavigation).WithMany(p => p.Attachments)
                .HasForeignKey(d => d.UploadedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.LogId);

            entity.HasIndex(e => e.TableAffected, "IX_AuditLogs_TableAffected");

            entity.HasIndex(e => new { e.TableAffected, e.RecordId }, "IX_AuditLogs_TableAffected_RecordId");

            entity.HasIndex(e => e.Timestamp, "IX_AuditLogs_Timestamp");

            entity.HasIndex(e => e.UserId, "IX_AuditLogs_UserId");

            entity.Property(e => e.Action).HasMaxLength(50);
            entity.Property(e => e.TableAffected).HasMaxLength(100);

            entity.HasOne(d => d.User).WithMany(p => p.AuditLogs)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Category>(entity =>
        {
            entity.HasIndex(e => e.ScopeId, "IX_Categories_ScopeId");

            entity.Property(e => e.CategoryName).HasMaxLength(200);
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Icon).HasMaxLength(50);

            entity.HasOne(d => d.Scope).WithMany(p => p.Categories)
                .HasForeignKey(d => d.ScopeId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<DataSource>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.ReliabilityLevel).HasMaxLength(50);
            entity.Property(e => e.SourceName).HasMaxLength(200);
        });

        modelBuilder.Entity<Emission>(entity =>
        {
            entity.HasIndex(e => e.ActivityId, "IX_Emissions_ActivityId");

            entity.HasIndex(e => e.Scope, "IX_Emissions_Scope");

            entity.HasIndex(e => new { e.Scope, e.ActivityId }, "IX_Emissions_Scope_ActivityId");

            entity.HasIndex(e => e.VerifiedBy, "IX_Emissions_VerifiedBy");

            entity.Property(e => e.CalculationMethod).HasMaxLength(200);
            entity.Property(e => e.Co2eq)
                .HasColumnType("decimal(18, 2)")
                .HasColumnName("CO2eq");
            entity.Property(e => e.Scope).HasMaxLength(10);

            entity.HasOne(d => d.Activity).WithMany(p => p.Emissions).HasForeignKey(d => d.ActivityId);

            entity.HasOne(d => d.VerifiedByNavigation).WithMany(p => p.Emissions).HasForeignKey(d => d.VerifiedBy);
        });

        modelBuilder.Entity<EmissionSource>(entity =>
        {
            entity.HasKey(e => e.SourceId);

            entity.HasIndex(e => e.CategoryId, "IX_EmissionSources_CategoryId");

            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Scope).HasMaxLength(10);
            entity.Property(e => e.SourceName).HasMaxLength(200);

            entity.HasOne(d => d.Category).WithMany(p => p.EmissionSources)
                .HasForeignKey(d => d.CategoryId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Fuel>(entity =>
        {
            entity.Property(e => e.EmissionFactor).HasColumnType("decimal(18, 6)");
            entity.Property(e => e.FuelName).HasMaxLength(200);
            entity.Property(e => e.SourceReference).HasMaxLength(500);
            entity.Property(e => e.Unit).HasMaxLength(50);
        });

        modelBuilder.Entity<Report>(entity =>
        {
            entity.HasIndex(e => e.CreatedAt, "IX_Reports_CreatedAt");

            entity.HasIndex(e => e.GeneratedBy, "IX_Reports_GeneratedBy");

            entity.HasIndex(e => new { e.GeneratedBy, e.CreatedAt }, "IX_Reports_GeneratedBy_CreatedAt");

            entity.HasIndex(e => e.Period, "IX_Reports_Period");

            entity.Property(e => e.FilePath).HasMaxLength(500);
            entity.Property(e => e.Format).HasMaxLength(20);
            entity.Property(e => e.Period).HasMaxLength(50);
            entity.Property(e => e.Scope).HasMaxLength(10);
            entity.Property(e => e.Title).HasMaxLength(300);

            entity.HasOne(d => d.GeneratedByNavigation).WithMany(p => p.Reports)
                .HasForeignKey(d => d.GeneratedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Scope>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Icon).HasMaxLength(50);
            entity.Property(e => e.ScopeName).HasMaxLength(100);
        });

        modelBuilder.Entity<Unit>(entity =>
        {
            entity.Property(e => e.Description).HasMaxLength(200);
            entity.Property(e => e.UnitName).HasMaxLength(50);
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email, "IX_Users_Email").IsUnique();

            entity.HasIndex(e => e.Username, "IX_Users_Username").IsUnique();

            entity.Property(e => e.Email).HasMaxLength(200);
            entity.Property(e => e.FullName).HasMaxLength(200);
            entity.Property(e => e.PasswordHash).HasMaxLength(500);
            entity.Property(e => e.Role).HasMaxLength(50);
            entity.Property(e => e.Username).HasMaxLength(100);
        });

        modelBuilder.Entity<Verification>(entity =>
        {
            entity.HasIndex(e => e.ActivityId, "IX_Verifications_ActivityId");

            entity.HasIndex(e => e.Status, "IX_Verifications_Status");

            entity.HasIndex(e => new { e.Status, e.VerificationDate }, "IX_Verifications_Status_VerificationDate");

            entity.HasIndex(e => e.VerifiedBy, "IX_Verifications_VerifiedBy");

            entity.Property(e => e.Notes).HasMaxLength(1000);
            entity.Property(e => e.Status).HasMaxLength(50);

            entity.HasOne(d => d.Activity).WithMany(p => p.Verifications).HasForeignKey(d => d.ActivityId);

            entity.HasOne(d => d.VerifiedByNavigation).WithMany(p => p.Verifications)
                .HasForeignKey(d => d.VerifiedBy)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
