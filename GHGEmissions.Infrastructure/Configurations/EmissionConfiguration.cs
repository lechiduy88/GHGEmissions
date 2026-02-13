using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class EmissionConfiguration : IEntityTypeConfiguration<Emission>
{
    public void Configure(EntityTypeBuilder<Emission> builder)
    {
        builder.HasKey(e => e.EmissionId);

        builder.Property(e => e.EmissionId)
            .ValueGeneratedOnAdd();

        builder.Property(e => e.CO2eq)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(e => e.Scope)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(e => e.CalculationMethod)
            .HasMaxLength(200);

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        // Indexes
        builder.HasIndex(e => e.ActivityId);
        builder.HasIndex(e => e.Scope);
        
        // Composite index for scope-based queries
        builder.HasIndex(e => new { e.Scope, e.ActivityId });

        // Check constraints
        builder.HasCheckConstraint("CK_Emission_CO2eq_NonNegative", "[CO2eq] >= 0");
        builder.HasCheckConstraint("CK_Emission_Scope_Valid", "[Scope] IN ('1', '2', '3')");

        // Relationships
        builder.HasOne(e => e.Activity)
            .WithMany(a => a.Emissions)
            .HasForeignKey(e => e.ActivityId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Verifier)
            .WithMany(u => u.VerifiedEmissions)
            .HasForeignKey(e => e.VerifiedBy)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
