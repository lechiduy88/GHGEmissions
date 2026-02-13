using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class UnitConfiguration : IEntityTypeConfiguration<Unit>
{
    public void Configure(EntityTypeBuilder<Unit> builder)
    {
        builder.HasKey(u => u.UnitId);

        builder.Property(u => u.UnitId)
            .ValueGeneratedOnAdd();

        builder.Property(u => u.UnitName)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Description)
            .HasMaxLength(200);

        builder.Property(u => u.IsActive)
            .IsRequired();

        builder.Property(u => u.CreatedAt)
            .IsRequired();

        // Seed data for common measurement units
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            // Mass units
            new Unit
            {
                UnitId = 1,
                UnitName = "kg",
                Description = "Kilogram - Đơn vị khối lượng (nhiên liệu rắn, lỏng)",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 2,
                UnitName = "tấn",
                Description = "Tấn - Đơn vị khối lượng lớn (than, nhiên liệu rắn)",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 3,
                UnitName = "tấn-km",
                Description = "Tấn-kilomet - Đơn vị vận tải hàng hóa",
                IsActive = true,
                CreatedAt = seedDate
            },

            // Volume units
            new Unit
            {
                UnitId = 4,
                UnitName = "lít",
                Description = "Lít - Đơn vị thể tích (xăng, dầu, nhiên liệu lỏng)",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 5,
                UnitName = "m³",
                Description = "Mét khối - Đơn vị thể tích (khí tự nhiên, khí công nghiệp)",
                IsActive = true,
                CreatedAt = seedDate
            },

            // Energy units
            new Unit
            {
                UnitId = 6,
                UnitName = "kWh",
                Description = "Kilowatt-giờ - Đơn vị điện năng",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 7,
                UnitName = "MWh",
                Description = "Megawatt-giờ - Đơn vị điện năng lớn",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 8,
                UnitName = "GJ",
                Description = "Gigajoule - Đơn vị năng lượng (hơi, nhiệt)",
                IsActive = true,
                CreatedAt = seedDate
            },
            new Unit
            {
                UnitId = 9,
                UnitName = "TJ",
                Description = "Terajoule - Đơn vị năng lượng lớn",
                IsActive = true,
                CreatedAt = seedDate
            },

            // Distance units
            new Unit
            {
                UnitId = 10,
                UnitName = "km",
                Description = "Kilomet - Đơn vị khoảng cách (vận tải)",
                IsActive = true,
                CreatedAt = seedDate
            },

            // Steam/Heat units
            new Unit
            {
                UnitId = 11,
                UnitName = "tấn hơi",
                Description = "Tấn hơi - Đơn vị hơi nước",
                IsActive = true,
                CreatedAt = seedDate
            },

            // Gas units
            new Unit
            {
                UnitId = 12,
                UnitName = "Nm³",
                Description = "Mét khối tiêu chuẩn - Đơn vị khí ở điều kiện chuẩn",
                IsActive = true,
                CreatedAt = seedDate
            }
        );
    }
}
