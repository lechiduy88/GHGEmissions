using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;
using Xunit;

namespace GHGEmissions.Tests.IdentityTests;

public class RoleConfigurationTest
{
    private ApplicationDbContext GetInMemoryDbContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        return context;
    }

    [Fact]
    public void Database_Should_Have_Three_Roles_Seeded()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var roles = context.Roles.ToList();

        // Assert
        Assert.Equal(3, roles.Count);
    }

    [Fact]
    public void Database_Should_Have_NhapLieuVien_Role()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var role = context.Roles.FirstOrDefault(r => r.Name == "Nhập liệu viên");

        // Assert
        Assert.NotNull(role);
        Assert.Equal("NHẬP LIỆU VIÊN", role.NormalizedName);
        Assert.Equal(1, role.Id);
    }

    [Fact]
    public void Database_Should_Have_KiemDinhVien_Role()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var role = context.Roles.FirstOrDefault(r => r.Name == "Kiểm định viên");

        // Assert
        Assert.NotNull(role);
        Assert.Equal("KIỂM ĐỊNH VIÊN", role.NormalizedName);
        Assert.Equal(2, role.Id);
    }

    [Fact]
    public void Database_Should_Have_QuanTriVien_Role()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var role = context.Roles.FirstOrDefault(r => r.Name == "Quản trị viên");

        // Assert
        Assert.NotNull(role);
        Assert.Equal("QUẢN TRỊ VIÊN", role.NormalizedName);
        Assert.Equal(3, role.Id);
    }

    [Fact]
    public void All_Roles_Should_Have_Unique_Ids()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var roleIds = context.Roles.Select(r => r.Id).ToList();

        // Assert
        Assert.Equal(3, roleIds.Distinct().Count());
    }

    [Fact]
    public void All_Roles_Should_Have_ConcurrencyStamp()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var roles = context.Roles.ToList();

        // Assert
        Assert.All(roles, role => Assert.False(string.IsNullOrEmpty(role.ConcurrencyStamp)));
    }
}
