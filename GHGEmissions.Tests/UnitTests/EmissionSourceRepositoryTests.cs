using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class EmissionSourceRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly EmissionSourceRepository _repository;

    public EmissionSourceRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new EmissionSourceRepository(_context);
    }

    [Fact]
    public async Task GetByScopeAsync_ReturnsSourcesForScope()
    {
        // Arrange
        var category = new Category { CategoryId = 1, CategoryName = "Test Category", ScopeId = 1 };
        await _context.Categories.AddAsync(category);
        
        var source1 = new EmissionSource { SourceId = 1, SourceName = "Source 1", Scope = "1", CategoryId = 1 };
        var source2 = new EmissionSource { SourceId = 2, SourceName = "Source 2", Scope = "1", CategoryId = 1 };
        var source3 = new EmissionSource { SourceId = 3, SourceName = "Source 3", Scope = "2", CategoryId = 1 };
        
        await _context.EmissionSources.AddRangeAsync(source1, source2, source3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByScopeAsync("1");

        // Assert
        Assert.Equal(2, result.Count());
        Assert.All(result, s => Assert.Equal("1", s.Scope));
    }

    [Fact]
    public async Task GetByCategoryAsync_ReturnsSourcesForCategory()
    {
        // Arrange
        var category1 = new Category { CategoryId = 1, CategoryName = "Category 1", ScopeId = 1 };
        var category2 = new Category { CategoryId = 2, CategoryName = "Category 2", ScopeId = 1 };
        await _context.Categories.AddRangeAsync(category1, category2);
        
        var source1 = new EmissionSource { SourceId = 1, SourceName = "Source 1", Scope = "1", CategoryId = 1 };
        var source2 = new EmissionSource { SourceId = 2, SourceName = "Source 2", Scope = "1", CategoryId = 1 };
        var source3 = new EmissionSource { SourceId = 3, SourceName = "Source 3", Scope = "1", CategoryId = 2 };
        
        await _context.EmissionSources.AddRangeAsync(source1, source2, source3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByCategoryAsync(1);

        // Assert
        Assert.Equal(2, result.Count());
        Assert.All(result, s => Assert.Equal(1, s.CategoryId));
    }

    [Fact]
    public async Task GetActiveSourcesAsync_ReturnsOnlyActiveSources()
    {
        // Arrange
        var category = new Category { CategoryId = 1, CategoryName = "Test Category", ScopeId = 1 };
        await _context.Categories.AddAsync(category);
        
        var source1 = new EmissionSource { SourceId = 1, SourceName = "Active Source", Scope = "1", CategoryId = 1, IsActive = true };
        var source2 = new EmissionSource { SourceId = 2, SourceName = "Inactive Source", Scope = "1", CategoryId = 1, IsActive = false };
        
        await _context.EmissionSources.AddRangeAsync(source1, source2);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetActiveSourcesAsync();

        // Assert
        Assert.Single(result);
        Assert.All(result, s => Assert.True(s.IsActive));
    }

    [Fact]
    public async Task AddAsync_AddsEmissionSource()
    {
        // Arrange
        var category = new Category { CategoryId = 1, CategoryName = "Test Category", ScopeId = 1 };
        await _context.Categories.AddAsync(category);
        await _context.SaveChangesAsync();
        
        var source = new EmissionSource 
        { 
            SourceName = "New Source", 
            Scope = "1", 
            CategoryId = 1,
            Description = "Test description"
        };

        // Act
        var result = await _repository.AddAsync(source);

        // Assert
        Assert.NotEqual(0, result.SourceId);
        Assert.Equal("New Source", result.SourceName);
        
        var savedSource = await _context.EmissionSources.FindAsync(result.SourceId);
        Assert.NotNull(savedSource);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
