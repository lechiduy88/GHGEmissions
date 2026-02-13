using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Tests.SeedDataTests;

public class CategorySeedDataTest
{
    [Fact]
    public void CategorySeedData_Should_Contain_10_Categories()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Categories")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var categories = context.Categories.ToList();

        // Assert
        Assert.Equal(10, categories.Count);
    }

    [Fact]
    public void CategorySeedData_Should_Have_Correct_Scope1_Categories()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope1Categories")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var scope1Categories = context.Categories
            .Where(c => c.ScopeId == 1)
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        // Assert
        Assert.Equal(3, scope1Categories.Count);
        Assert.Equal("Đốt cháy cố định", scope1Categories[0].CategoryName);
        Assert.Equal("Đốt cháy di động", scope1Categories[1].CategoryName);
        Assert.Equal("Phát thải rò rỉ", scope1Categories[2].CategoryName);
    }

    [Fact]
    public void CategorySeedData_Should_Have_Correct_Scope2_Categories()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope2Categories")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var scope2Categories = context.Categories
            .Where(c => c.ScopeId == 2)
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        // Assert
        Assert.Equal(3, scope2Categories.Count);
        Assert.Equal("Điện", scope2Categories[0].CategoryName);
        Assert.Equal("Hơi", scope2Categories[1].CategoryName);
        Assert.Equal("Nhiệt", scope2Categories[2].CategoryName);
    }

    [Fact]
    public void CategorySeedData_Should_Have_Correct_Scope3_Categories()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope3Categories")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var scope3Categories = context.Categories
            .Where(c => c.ScopeId == 3)
            .OrderBy(c => c.DisplayOrder)
            .ToList();

        // Assert
        Assert.Equal(4, scope3Categories.Count);
        Assert.Equal("Dịch vụ vận tải", scope3Categories[0].CategoryName);
        Assert.Equal("Sử dụng sản phẩm bên ngoài", scope3Categories[1].CategoryName);
        Assert.Equal("Sử dụng sản phẩm của tổ chức", scope3Categories[2].CategoryName);
        Assert.Equal("Các nguồn khác", scope3Categories[3].CategoryName);
    }

    [Fact]
    public void CategorySeedData_All_Categories_Should_Be_Active()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ActiveCategories")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var categories = context.Categories.ToList();

        // Assert
        Assert.All(categories, c => Assert.True(c.IsActive));
    }

    [Fact]
    public void CategorySeedData_All_Categories_Should_Have_Icons()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_CategoryIcons")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var categories = context.Categories.ToList();

        // Assert
        Assert.All(categories, c => Assert.False(string.IsNullOrEmpty(c.Icon)));
    }

    [Fact]
    public void CategorySeedData_Should_Have_Correct_CreatedAt_Date()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_CategoryDates")
            .Options;
        var expectedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var categories = context.Categories.ToList();

        // Assert
        Assert.All(categories, c => Assert.Equal(expectedDate, c.CreatedAt));
        Assert.All(categories, c => Assert.Equal(expectedDate, c.UpdatedAt));
    }

    [Fact]
    public void CategorySeedData_Should_Have_Valid_Foreign_Keys()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_CategoryForeignKeys")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var categories = context.Categories.Include(c => c.Scope).ToList();

        // Assert
        Assert.All(categories, c => 
        {
            Assert.NotNull(c.Scope);
            Assert.InRange(c.ScopeId, 1, 3);
        });
    }
}
