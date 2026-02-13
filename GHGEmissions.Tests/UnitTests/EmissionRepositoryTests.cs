using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class EmissionRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly EmissionRepository _repository;

    public EmissionRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new EmissionRepository(_context);
    }

    [Fact]
    public async Task AddAsync_AddsEmission()
    {
        // Arrange
        var emission = new Emission { ActivityId = 1, CO2eq = 100, Scope = "1" };
        
        // Act
        var result = await _repository.AddAsync(emission);

        // Assert
        Assert.NotEqual(0, result.EmissionId);
        Assert.Equal(100, result.CO2eq);
    }

    [Fact]
    public async Task GetByIdAsync_ReturnsEmission()
    {
        // Arrange
        var emission = new Emission { ActivityId = 1, CO2eq = 100, Scope = "1" };
        var added = await _repository.AddAsync(emission);

        // Act
        var result = await _repository.GetByIdAsync(added.EmissionId);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(added.EmissionId, result.EmissionId);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
