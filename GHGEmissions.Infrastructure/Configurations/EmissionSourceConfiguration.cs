using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class EmissionSourceConfiguration : IEntityTypeConfiguration<EmissionSource>
{
    public void Configure(EntityTypeBuilder<EmissionSource> builder)
    {
        builder.HasKey(es => es.SourceId);

        builder.Property(es => es.SourceId)
            .ValueGeneratedOnAdd();

        builder.Property(es => es.SourceName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(es => es.Scope)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(es => es.Location)
            .IsRequired()
            .HasMaxLength(50)
            .HasDefaultValue("VPIC1");

        builder.Property(es => es.Description)
            .HasMaxLength(500);

        builder.Property(es => es.IsActive)
            .IsRequired();

        builder.Property(es => es.CreatedAt)
            .IsRequired();

        builder.Property(es => es.UpdatedAt)
            .IsRequired();

        // Check constraints
        builder.HasCheckConstraint("CK_EmissionSource_Scope_Valid", "[Scope] IN ('1', '2', '3')");

        // Relationships
        builder.HasOne(es => es.Category)
            .WithMany(c => c.EmissionSources)
            .HasForeignKey(es => es.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(es => es.Activities)
            .WithOne(a => a.Source)
            .HasForeignKey(a => a.SourceId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed data
        SeedEmissionSources(builder);
    }

    private void SeedEmissionSources(EntityTypeBuilder<EmissionSource> builder)
    {
        var baseDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        builder.HasData(
            // Scope 1 - Stationary Combustion
            new EmissionSource { SourceId = 1, SourceName = "Lò hơi", Scope = "1", CategoryId = 1, Location = "VPIC1", Description = "Lò hơi công nghiệp đốt nhiên liệu", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 2, SourceName = "Máy phát điện", Scope = "1", CategoryId = 1, Location = "VPIC1", Description = "Máy phát điện dự phòng", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 3, SourceName = "Lò nung", Scope = "1", CategoryId = 1, Location = "VPIC1", Description = "Lò nung sản xuất", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 1 - Mobile Combustion
            new EmissionSource { SourceId = 4, SourceName = "Xe ô tô công ty", Scope = "1", CategoryId = 2, Location = "VPIC1", Description = "Xe ô tô do công ty sở hữu", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 5, SourceName = "Xe tải công ty", Scope = "1", CategoryId = 2, Location = "VPIC1", Description = "Xe tải vận chuyển hàng hóa", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 6, SourceName = "Xe máy công ty", Scope = "1", CategoryId = 2, Location = "VPIC1", Description = "Xe máy của công ty", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 7, SourceName = "Xe nâng", Scope = "1", CategoryId = 2, Location = "VPIC1", Description = "Xe nâng trong kho", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 1 - Fugitive Emissions
            new EmissionSource { SourceId = 8, SourceName = "Hệ thống điều hòa", Scope = "1", CategoryId = 3, Location = "VPIC1", Description = "Rò rỉ môi chất lạnh từ điều hòa", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 9, SourceName = "Hệ thống PCCC", Scope = "1", CategoryId = 3, Location = "VPIC1", Description = "Rò rỉ từ hệ thống phòng cháy chữa cháy", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 2 - Electricity
            new EmissionSource { SourceId = 10, SourceName = "Điện văn phòng", Scope = "2", CategoryId = 4, Location = "VPIC1", Description = "Tiêu thụ điện năng văn phòng", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 11, SourceName = "Điện nhà máy", Scope = "2", CategoryId = 4, Location = "VPIC1", Description = "Tiêu thụ điện năng nhà máy sản xuất", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 12, SourceName = "Điện kho bãi", Scope = "2", CategoryId = 4, Location = "VPIC1", Description = "Tiêu thụ điện năng kho bãi", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 2 - Steam
            new EmissionSource { SourceId = 13, SourceName = "Hơi sản xuất", Scope = "2", CategoryId = 5, Location = "VPIC1", Description = "Hơi nước mua từ bên ngoài cho sản xuất", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 2 - Heat
            new EmissionSource { SourceId = 14, SourceName = "Nhiệt sản xuất", Scope = "2", CategoryId = 6, Location = "VPIC1", Description = "Nhiệt năng mua từ bên ngoài", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 3 - Transportation
            new EmissionSource { SourceId = 15, SourceName = "Vận chuyển hàng hóa thuê ngoài", Scope = "3", CategoryId = 7, Location = "VPIC1", Description = "Thuê xe vận chuyển hàng hóa", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 16, SourceName = "Đi lại công tác", Scope = "3", CategoryId = 7, Location = "VPIC1", Description = "Đi lại công tác của nhân viên", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 3 - Purchased Goods
            new EmissionSource { SourceId = 17, SourceName = "Nguyên vật liệu", Scope = "3", CategoryId = 8, Location = "VPIC1", Description = "Phát thải từ sản xuất nguyên vật liệu mua vào", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 3 - Use of Sold Products
            new EmissionSource { SourceId = 18, SourceName = "Sử dụng sản phẩm", Scope = "3", CategoryId = 9, Location = "VPIC1", Description = "Phát thải từ sử dụng sản phẩm của công ty", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },

            // Scope 3 - Other
            new EmissionSource { SourceId = 19, SourceName = "Xử lý chất thải", Scope = "3", CategoryId = 10, Location = "VPIC1", Description = "Phát thải từ xử lý chất thải", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate },
            new EmissionSource { SourceId = 20, SourceName = "Đi lại nhân viên", Scope = "3", CategoryId = 10, Location = "VPIC1", Description = "Đi lại hàng ngày của nhân viên", IsActive = true, CreatedAt = baseDate, UpdatedAt = baseDate }
        );
    }
}
