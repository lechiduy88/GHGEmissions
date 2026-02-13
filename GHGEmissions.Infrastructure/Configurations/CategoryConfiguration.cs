using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasKey(c => c.CategoryId);

        builder.Property(c => c.CategoryId)
            .ValueGeneratedOnAdd();

        builder.Property(c => c.CategoryName)
            .IsRequired()
            .HasMaxLength(200);

        builder.Property(c => c.Description)
            .HasMaxLength(500);

        builder.Property(c => c.Icon)
            .HasMaxLength(50);

        builder.Property(c => c.DisplayOrder)
            .IsRequired();

        builder.Property(c => c.IsActive)
            .IsRequired();

        builder.Property(c => c.CreatedAt)
            .IsRequired();

        builder.Property(c => c.UpdatedAt)
            .IsRequired();

        // Relationships
        builder.HasOne(c => c.Scope)
            .WithMany(s => s.Categories)
            .HasForeignKey(c => c.ScopeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.EmissionSources)
            .WithOne(es => es.Category)
            .HasForeignKey(es => es.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed Data for 9 Categories (3 per Scope)
        var seedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Scope 1 Categories (Direct Emissions)
        builder.HasData(
            new Category
            {
                CategoryId = 1,
                ScopeId = 1,
                CategoryName = "Đốt cháy cố định",
                Description = "Phát thải từ đốt cháy nhiên liệu tại nguồn cố định (lò hơi, máy phát điện, lò nung)",
                Icon = "fire",
                DisplayOrder = 1,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 2,
                ScopeId = 1,
                CategoryName = "Đốt cháy di động",
                Description = "Phát thải từ phương tiện vận tải do tổ chức sở hữu hoặc kiểm soát (xe ô tô, xe máy, xe nâng)",
                Icon = "car",
                DisplayOrder = 2,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 3,
                ScopeId = 1,
                CategoryName = "Phát thải rò rỉ",
                Description = "Phát thải từ môi chất lạnh, khí công nghiệp, nước thải, hệ thống PCCC",
                Icon = "cloud",
                DisplayOrder = 3,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            // Scope 2 Categories (Indirect Emissions from Purchased Energy)
            new Category
            {
                CategoryId = 4,
                ScopeId = 2,
                CategoryName = "Điện",
                Description = "Phát thải gián tiếp từ điện năng tiêu thụ mua từ bên ngoài",
                Icon = "bolt",
                DisplayOrder = 1,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 5,
                ScopeId = 2,
                CategoryName = "Hơi",
                Description = "Phát thải từ hơi nước mua từ bên ngoài (tính theo entanpi và hiệu suất)",
                Icon = "experiment",
                DisplayOrder = 2,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 6,
                ScopeId = 2,
                CategoryName = "Nhiệt",
                Description = "Phát thải từ nhiệt năng mua từ bên ngoài (chỉ cần tương nhiệt)",
                Icon = "heat-map",
                DisplayOrder = 3,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            // Scope 3 Categories (Other Indirect Emissions)
            new Category
            {
                CategoryId = 7,
                ScopeId = 3,
                CategoryName = "Dịch vụ vận tải",
                Description = "Phát thải từ vận chuyển hàng hóa và dịch vụ mua vào",
                Icon = "truck",
                DisplayOrder = 1,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 8,
                ScopeId = 3,
                CategoryName = "Sử dụng sản phẩm bên ngoài",
                Description = "Phát thải từ sản xuất nhiên liệu và năng lượng mua vào",
                Icon = "shopping",
                DisplayOrder = 2,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 9,
                ScopeId = 3,
                CategoryName = "Sử dụng sản phẩm của tổ chức",
                Description = "Phát thải từ vận chuyển và phân phối sản phẩm của tổ chức",
                Icon = "box",
                DisplayOrder = 3,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            },
            new Category
            {
                CategoryId = 10,
                ScopeId = 3,
                CategoryName = "Các nguồn khác",
                Description = "Phát thải từ xử lý chất thải và các hoạt động gián tiếp khác",
                Icon = "more",
                DisplayOrder = 4,
                IsActive = true,
                CreatedAt = seedDate,
                UpdatedAt = seedDate
            }
        );
    }
}
