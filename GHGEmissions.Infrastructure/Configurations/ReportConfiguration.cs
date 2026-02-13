using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.HasKey(r => r.ReportId);

        builder.Property(r => r.ReportId)
            .ValueGeneratedOnAdd();

        builder.Property(r => r.Title)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(r => r.Period)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(r => r.Scope)
            .HasMaxLength(10);

        builder.Property(r => r.FilePath)
            .IsRequired()
            .HasMaxLength(500);

        builder.Property(r => r.Format)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(r => r.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(r => r.Period);
        builder.HasIndex(r => r.GeneratedBy);
        builder.HasIndex(r => r.CreatedAt);
        
        // Composite index for common query patterns
        builder.HasIndex(r => new { r.GeneratedBy, r.CreatedAt });

        // Relationships
        builder.HasOne(r => r.Generator)
            .WithMany(u => u.Reports)
            .HasForeignKey(r => r.GeneratedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
