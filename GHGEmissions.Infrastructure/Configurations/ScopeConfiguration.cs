using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using GHGEmissions.Core.Entities;

namespace GHGEmissions.Infrastructure.Configurations;

public class ScopeConfiguration : IEntityTypeConfiguration<Scope>
{
    public void Configure(EntityTypeBuilder<Scope> builder)
    {
        builder.HasKey(s => s.ScopeId);

        builder.Property(s => s.ScopeId)
            .ValueGeneratedOnAdd();

        builder.Property(s => s.ScopeName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(s => s.Description)
            .HasMaxLength(500);

        builder.Property(s => s.Icon)
            .HasMaxLength(50);

        builder.Property(s => s.DisplayOrder)
            .IsRequired();

        builder.Property(s => s.CreatedAt)
            .IsRequired();

        // Relationships
        builder.HasMany(s => s.Categories)
            .WithOne(c => c.Scope)
            .HasForeignKey(c => c.ScopeId)
            .OnDelete(DeleteBehavior.Restrict);

        // Seed Data for 3 Scopes
        builder.HasData(
            new Scope
            {
                ScopeId = 1,
                ScopeName = "Phạm vi 1",
                Description = "Phát thải trực tiếp từ các nguồn thuộc sở hữu hoặc kiểm soát của tổ chức (đốt cháy cố định, đốt cháy di động, phát thải rò rỉ)",
                Icon = "fire",
                DisplayOrder = 1,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Scope
            {
                ScopeId = 2,
                ScopeName = "Phạm vi 2",
                Description = "Phát thải gián tiếp từ năng lượng mua vào (điện, hơi, nhiệt)",
                Icon = "bolt",
                DisplayOrder = 2,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            },
            new Scope
            {
                ScopeId = 3,
                ScopeName = "Phạm vi 3",
                Description = "Phát thải gián tiếp khác trong chuỗi giá trị (dịch vụ vận tải, sử dụng sản phẩm bên ngoài, sử dụng sản phẩm của tổ chức, các nguồn khác)",
                Icon = "global",
                DisplayOrder = 3,
                CreatedAt = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc)
            }
        );
    }
}
