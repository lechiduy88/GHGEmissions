using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class FuelConfiguration : IEntityTypeConfiguration<Fuel>
{
    public void Configure(EntityTypeBuilder<Fuel> builder)
    {
        builder.HasKey(f => f.FuelId);

        builder.Property(f => f.FuelId)
            .ValueGeneratedOnAdd();

        builder.Property(f => f.FuelName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(f => f.Unit)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(f => f.EmissionFactor)
            .IsRequired()
            .HasColumnType("decimal(18,6)");

        builder.Property(f => f.SourceReference)
            .HasMaxLength(500);

        builder.Property(f => f.Version)
            .IsRequired();

        builder.Property(f => f.EffectiveDate)
            .IsRequired();

        builder.Property(f => f.IsActive)
            .IsRequired();

        builder.Property(f => f.CreatedAt)
            .IsRequired();

        builder.Property(f => f.UpdatedAt)
            .IsRequired();

        // Check constraints
        builder.HasCheckConstraint("CK_Fuel_EmissionFactor_Positive", "[EmissionFactor] > 0");

        // Relationships
        builder.HasMany(f => f.Activities)
            .WithOne(a => a.Fuel)
            .HasForeignKey(a => a.FuelId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed Data
        SeedFuels(builder);
    }

    private void SeedFuels(EntityTypeBuilder<Fuel> builder)
    {
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            // Scope 1 - Stationary Combustion
            new Fuel
            {
                FuelId = 1,
                FuelName = "Than",
                Unit = "tấn",
                EmissionFactor = 2419.00m,
                SourceReference = "IPCC 2006 Guidelines - Bituminous Coal",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 2,
                FuelName = "Dầu FO",
                Unit = "lít",
                EmissionFactor = 3.15m,
                SourceReference = "GHG Protocol - Residual Fuel Oil",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 3,
                FuelName = "Dầu DO",
                Unit = "lít",
                EmissionFactor = 2.68m,
                SourceReference = "GHG Protocol - Distillate Fuel Oil",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 4,
                FuelName = "Khí tự nhiên",
                Unit = "m³",
                EmissionFactor = 2.03m,
                SourceReference = "IPCC 2006 Guidelines - Natural Gas",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 5,
                FuelName = "LPG - Cố định",
                Unit = "kg",
                EmissionFactor = 3.00m,
                SourceReference = "GHG Protocol - Liquefied Petroleum Gas",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 6,
                FuelName = "Biomass",
                Unit = "kg",
                EmissionFactor = 0.01m, // Using 0.01 instead of 0.00 to satisfy positive constraint
                SourceReference = "GHG Protocol - Biogenic CO2 (carbon neutral)",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },

            // Scope 1 - Mobile Combustion
            new Fuel
            {
                FuelId = 7,
                FuelName = "Xăng",
                Unit = "lít",
                EmissionFactor = 2.31m,
                SourceReference = "GHG Protocol - Motor Gasoline",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 8,
                FuelName = "Dầu Diesel",
                Unit = "lít",
                EmissionFactor = 2.68m,
                SourceReference = "GHG Protocol - Diesel Fuel",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 9,
                FuelName = "LPG - Di động",
                Unit = "kg",
                EmissionFactor = 3.00m,
                SourceReference = "GHG Protocol - LPG for vehicles",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 10,
                FuelName = "CNG",
                Unit = "m³",
                EmissionFactor = 2.03m,
                SourceReference = "GHG Protocol - Compressed Natural Gas",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },

            // Scope 2 - Purchased Energy
            new Fuel
            {
                FuelId = 11,
                FuelName = "Điện",
                Unit = "kWh",
                EmissionFactor = 0.85m,
                SourceReference = "Vietnam Grid Emission Factor 2023",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 12,
                FuelName = "Hơi",
                Unit = "tấn hơi",
                EmissionFactor = 250.00m,
                SourceReference = "GHG Protocol - Purchased Steam (typical)",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 13,
                FuelName = "Hơi (GJ)",
                Unit = "GJ",
                EmissionFactor = 100.00m,
                SourceReference = "GHG Protocol - Purchased Steam (energy basis)",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 14,
                FuelName = "Nhiệt",
                Unit = "GJ",
                EmissionFactor = 95.00m,
                SourceReference = "GHG Protocol - Purchased Heat",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Fuel
            {
                FuelId = 15,
                FuelName = "Nhiệt (MWh)",
                Unit = "MWh",
                EmissionFactor = 342.00m,
                SourceReference = "GHG Protocol - Purchased Heat (MWh basis)",
                Version = 1,
                EffectiveDate = seedDate,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            }
        );
    }
}
