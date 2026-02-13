using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

/// <summary>
/// Unit tests for the generic Repository implementation
/// </summary>
public class RepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly Repository<Unit> _repository;

    public RepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new Repository<Unit>(_context);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnEntity_WhenEntityExists()
    {
        // Arrange
        var unit = new Unit { UnitName = "kg", Description = "Kilogram" };
        await _context.Units.AddAsync(unit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(unit.UnitId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(unit.UnitId, result.UnitId);
        Assert.Equal("kg", result.UnitName);
    }

    [Fact]
    public async Task GetByIdAsync_ShouldReturnNull_WhenEntityDoesNotExist()
    {
        // Act
        var result = await _repository.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetAllAsync_ShouldReturnAllEntities()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetAllAsync();

        // Assert
        Assert.NotNull(result);
        Assert.Equal(3, result.Count());
    }

    [Fact]
    public async Task FindAsync_ShouldReturnMatchingEntities()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.FindAsync(u => u.UnitName.Contains("k"));

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Count()); // kg and kWh
    }

    [Fact]
    public async Task FirstOrDefaultAsync_ShouldReturnFirstMatchingEntity()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.FirstOrDefaultAsync(u => u.UnitName == "kg");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("kg", result.UnitName);
    }

    [Fact]
    public async Task FirstOrDefaultAsync_ShouldReturnNull_WhenNoMatch()
    {
        // Act
        var result = await _repository.FirstOrDefaultAsync(u => u.UnitName == "nonexistent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetPagedAsync_ShouldReturnCorrectPageAndCount()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" },
            new Unit { UnitName = "ton", Description = "Ton" },
            new Unit { UnitName = "GJ", Description = "Gigajoule" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var (items, totalCount) = await _repository.GetPagedAsync(
            pageNumber: 2,
            pageSize: 2,
            orderBy: q => q.OrderBy(u => u.UnitName));

        // Assert
        Assert.Equal(5, totalCount);
        Assert.Equal(2, items.Count());
        Assert.Equal("kWh", items.First().UnitName); // Third item alphabetically
    }

    [Fact]
    public async Task GetPagedAsync_WithFilter_ShouldReturnFilteredResults()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var (items, totalCount) = await _repository.GetPagedAsync(
            pageNumber: 1,
            pageSize: 10,
            filter: u => u.UnitName.Contains("k"));

        // Assert
        Assert.Equal(2, totalCount);
        Assert.Equal(2, items.Count());
    }

    [Fact]
    public async Task ExistsAsync_ShouldReturnTrue_WhenEntityExists()
    {
        // Arrange
        var unit = new Unit { UnitName = "kg", Description = "Kilogram" };
        await _context.Units.AddAsync(unit);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.ExistsAsync(u => u.UnitName == "kg");

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ExistsAsync_ShouldReturnFalse_WhenEntityDoesNotExist()
    {
        // Act
        var result = await _repository.ExistsAsync(u => u.UnitName == "nonexistent");

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task CountAsync_WithoutPredicate_ShouldReturnTotalCount()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.CountAsync();

        // Assert
        Assert.Equal(3, result);
    }

    [Fact]
    public async Task CountAsync_WithPredicate_ShouldReturnFilteredCount()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" },
            new Unit { UnitName = "kWh", Description = "Kilowatt-hour" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.CountAsync(u => u.UnitName.Contains("k"));

        // Assert
        Assert.Equal(2, result);
    }

    [Fact]
    public async Task AddAsync_ShouldAddEntityToDatabase()
    {
        // Arrange
        var unit = new Unit { UnitName = "kg", Description = "Kilogram" };

        // Act
        var result = await _repository.AddAsync(unit);

        // Assert
        Assert.NotNull(result);
        Assert.True(result.UnitId > 0);
        Assert.Equal(1, await _context.Units.CountAsync());
    }

    [Fact]
    public async Task AddRangeAsync_ShouldAddMultipleEntities()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" }
        };

        // Act
        await _repository.AddRangeAsync(units);

        // Assert
        Assert.Equal(2, await _context.Units.CountAsync());
    }

    [Fact]
    public async Task UpdateAsync_ShouldUpdateEntity()
    {
        // Arrange
        var unit = new Unit { UnitName = "kg", Description = "Kilogram" };
        await _context.Units.AddAsync(unit);
        await _context.SaveChangesAsync();

        // Act
        unit.Description = "Updated Description";
        await _repository.UpdateAsync(unit);

        // Assert
        var updated = await _context.Units.FindAsync(unit.UnitId);
        Assert.NotNull(updated);
        Assert.Equal("Updated Description", updated.Description);
    }

    [Fact]
    public async Task DeleteAsync_ShouldRemoveEntity()
    {
        // Arrange
        var unit = new Unit { UnitName = "kg", Description = "Kilogram" };
        await _context.Units.AddAsync(unit);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteAsync(unit);

        // Assert
        Assert.Equal(0, await _context.Units.CountAsync());
    }

    [Fact]
    public async Task DeleteRangeAsync_ShouldRemoveMultipleEntities()
    {
        // Arrange
        var units = new[]
        {
            new Unit { UnitName = "kg", Description = "Kilogram" },
            new Unit { UnitName = "liter", Description = "Liter" }
        };
        await _context.Units.AddRangeAsync(units);
        await _context.SaveChangesAsync();

        // Act
        await _repository.DeleteRangeAsync(units);

        // Assert
        Assert.Equal(0, await _context.Units.CountAsync());
    }

    [Fact]
    public void Constructor_ShouldThrowArgumentNullException_WhenContextIsNull()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(() => new Repository<Unit>(null!));
    }
}
