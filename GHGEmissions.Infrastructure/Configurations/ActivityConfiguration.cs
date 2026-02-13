using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class ActivityConfiguration : IEntityTypeConfiguration<Activity>
{
    public void Configure(EntityTypeBuilder<Activity> builder)
    {
        builder.HasKey(a => a.ActivityId);

        builder.Property(a => a.ActivityId)
            .ValueGeneratedOnAdd();

        builder.Property(a => a.Quantity)
            .IsRequired()
            .HasColumnType("decimal(18,4)");

        builder.Property(a => a.Unit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(a => a.EquipmentName)
            .IsRequired()
            .HasMaxLength(300);

        builder.Property(a => a.Location)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("VPIC1");

        builder.Property(a => a.Period)
            .IsRequired();

        builder.Property(a => a.InputMode)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(a => a.IsYearlyTotal)
            .IsRequired();

        builder.Property(a => a.CreatedAt)
            .IsRequired();

        builder.Property(a => a.UpdatedAt)
            .IsRequired();

        // Indexes for performance
        builder.HasIndex(a => a.Period);
        builder.HasIndex(a => a.SourceId);
        builder.HasIndex(a => a.FuelId);
        builder.HasIndex(a => a.CreatedBy);
        builder.HasIndex(a => a.Location);
        
        // Composite indexes for common query patterns
        builder.HasIndex(a => new { a.Period, a.SourceId });
        builder.HasIndex(a => new { a.Period, a.FuelId });
        builder.HasIndex(a => new { a.SourceId, a.FuelId });
        builder.HasIndex(a => new { a.Location, a.Period });

        // Check constraints
        builder.HasCheckConstraint("CK_Activity_Quantity_Positive", "[Quantity] > 0");

        // Relationships
        builder.HasOne(a => a.Source)
            .WithMany(es => es.Activities)
            .HasForeignKey(a => a.SourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Fuel)
            .WithMany(f => f.Activities)
            .HasForeignKey(a => a.FuelId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.DataSource)
            .WithMany(ds => ds.Activities)
            .HasForeignKey(a => a.DataSourceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.Creator)
            .WithMany(u => u.Activities)
            .HasForeignKey(a => a.CreatedBy)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(a => a.Emissions)
            .WithOne(e => e.Activity)
            .HasForeignKey(e => e.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Attachments)
            .WithOne(at => at.Activity)
            .HasForeignKey(at => at.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(a => a.Verifications)
            .WithOne(v => v.Activity)
            .HasForeignKey(v => v.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
