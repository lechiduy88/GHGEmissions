using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class ActivityRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly ActivityRepository _repository;

    public ActivityRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new ActivityRepository(_context);
    }

    [Fact]
    public async Task GetBySourceAsync_ReturnsActivitiesForSource()
    {
        // Arrange
        var category = new Category { CategoryId = 1, CategoryName = "Test", ScopeId = 1 };
        var source = new EmissionSource { SourceId = 1, SourceName = "Source 1", Scope = "1", CategoryId = 1 };
        var fuel = new Fuel { FuelId = 1, FuelName = "Fuel 1", Unit = "kg" };
        var dataSource = new DataSource { DataSourceId = 1, SourceName = "Test Source" };
        
        await _context.Categories.AddAsync(category);
        await _context.EmissionSources.AddAsync(source);
        await _context.Fuels.AddAsync(fuel);
        await _context.DataSources.AddAsync(dataSource);
        await _context.SaveChangesAsync();

        var activity = new Activity 
        { 
            SourceId = 1, 
            FuelId = 1, 
            DataSourceId = 1,
            Quantity = 100,
            Unit = "kg",
            EquipmentName = "Test",
            Period = DateTime.UtcNow,
            CreatedBy = 1
        };
        await _context.Activities.AddAsync(activity);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetBySourceAsync(1);

        // Assert
        Assert.Single(result);
        Assert.Equal(1, result.First().SourceId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
