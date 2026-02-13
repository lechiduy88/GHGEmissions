using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class VerificationConfiguration : IEntityTypeConfiguration<Verification>
{
    public void Configure(EntityTypeBuilder<Verification> builder)
    {
        builder.HasKey(v => v.VerificationId);

        builder.Property(v => v.VerificationId)
            .ValueGeneratedOnAdd();

        builder.Property(v => v.VerificationDate)
            .IsRequired();

        builder.Property(v => v.Status)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(v => v.Notes)
            .HasMaxLength(1000);

        builder.Property(v => v.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(v => v.ActivityId);
        builder.HasIndex(v => v.Status);
        builder.HasIndex(v => v.VerifiedBy);
        
        // Filtered index for pending verifications (common query pattern)
        builder.HasIndex(v => new { v.Status, v.VerificationDate });

        // Check constraints
        builder.HasCheckConstraint("CK_Verification_Status_Valid", "[Status] IN ('pending', 'verified', 'rejected')");

        // Relationships
        builder.HasOne(v => v.Activity)
            .WithMany(a => a.Verifications)
            .HasForeignKey(v => v.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(v => v.Verifier)
            .WithMany(u => u.Verifications)
            .HasForeignKey(v => v.VerifiedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
