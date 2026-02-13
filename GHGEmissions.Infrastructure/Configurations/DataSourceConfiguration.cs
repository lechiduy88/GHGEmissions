using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class DataSourceConfiguration : IEntityTypeConfiguration<DataSource>
{
    public void Configure(EntityTypeBuilder<DataSource> builder)
    {
        builder.HasKey(ds => ds.DataSourceId);

        builder.Property(ds => ds.DataSourceId)
            .ValueGeneratedOnAdd();

        builder.Property(ds => ds.SourceName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(ds => ds.Description)
            .HasMaxLength(500);

        builder.Property(ds => ds.ReliabilityLevel)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(ds => ds.IsActive)
            .IsRequired();

        builder.Property(ds => ds.CreatedAt)
            .IsRequired();

        // Seed data for common data sources
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            new DataSource
            {
                DataSourceId = 1,
                SourceName = "Đo liên tục",
                Description = "Dữ liệu từ hệ thống đo đạc liên tục tự động (CEMS - Continuous Emission Monitoring System)",
                ReliabilityLevel = "high",
                IsActive = true,
                CreatedAt = seedDate
            },
            new DataSource
            {
                DataSourceId = 2,
                SourceName = "Hóa đơn",
                Description = "Dữ liệu từ hóa đơn mua nhiên liệu, điện, hơi từ nhà cung cấp",
                ReliabilityLevel = "high",
                IsActive = true,
                CreatedAt = seedDate
            },
            new DataSource
            {
                DataSourceId = 3,
                SourceName = "Thống kê",
                Description = "Dữ liệu từ báo cáo thống kê định kỳ, sổ sách ghi chép",
                ReliabilityLevel = "medium",
                IsActive = true,
                CreatedAt = seedDate
            },
            new DataSource
            {
                DataSourceId = 4,
                SourceName = "Ước tính",
                Description = "Dữ liệu ước tính dựa trên công suất, thời gian vận hành hoặc các phương pháp tính toán",
                ReliabilityLevel = "low",
                IsActive = true,
                CreatedAt = seedDate
            },
            new DataSource
            {
                DataSourceId = 5,
                SourceName = "Từ nhà cung cấp",
                Description = "Dữ liệu phát thải được cung cấp trực tiếp từ nhà cung cấp sản phẩm/dịch vụ",
                ReliabilityLevel = "medium",
                IsActive = true,
                CreatedAt = seedDate
            }
        );
    }
}
