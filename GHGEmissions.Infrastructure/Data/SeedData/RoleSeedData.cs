using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Infrastructure.Data.SeedData;

public static class RoleSeedData
{
    public static void SeedRoles(ModelBuilder modelBuilder)
    {
        // Define the three roles required by the system
        var roles = new[]
        {
            new IdentityRole<int>
            {
                Id = 1,
                Name = "Nhập liệu viên",
                NormalizedName = "NHẬP LIỆU VIÊN",
                ConcurrencyStamp = "1a2b3c4d-5e6f-7g8h-9i0j-1k2l3m4n5o6p"
            },
            new IdentityRole<int>
            {
                Id = 2,
                Name = "Kiểm định viên",
                NormalizedName = "KIỂM ĐỊNH VIÊN",
                ConcurrencyStamp = "2b3c4d5e-6f7g-8h9i-0j1k-2l3m4n5o6p7q"
            },
            new IdentityRole<int>
            {
                Id = 3,
                Name = "Quản trị viên",
                NormalizedName = "QUẢN TRỊ VIÊN",
                ConcurrencyStamp = "3c4d5e6f-7g8h-9i0j-1k2l-3m4n5o6p7q8r"
            }
        };

        modelBuilder.Entity<IdentityRole<int>>().HasData(roles);
    }
}
