using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.HasKey(al => al.LogId);

        builder.Property(al => al.LogId)
            .ValueGeneratedOnAdd();

        builder.Property(al => al.Action)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(al => al.TableAffected)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(al => al.RecordId)
            .IsRequired();

        builder.Property(al => al.ChangesBefore)
            .HasColumnType("nvarchar(max)");

        builder.Property(al => al.ChangesAfter)
            .HasColumnType("nvarchar(max)");

        builder.Property(al => al.Timestamp)
            .IsRequired();

        // Indexes for performance
        builder.HasIndex(al => al.UserId);
        builder.HasIndex(al => al.TableAffected);
        builder.HasIndex(al => al.Timestamp);
        builder.HasIndex(al => new { al.TableAffected, al.RecordId });

        // Relationships
        builder.HasOne(al => al.User)
            .WithMany(u => u.AuditLogs)
            .HasForeignKey(al => al.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
