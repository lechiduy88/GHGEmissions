using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Infrastructure.Repositories;

namespace GHGEmissions.Tests.UnitTests;

public class FuelRepositoryTests : IDisposable
{
    private readonly ApplicationDbContext _context;
    private readonly FuelRepository _repository;

    public FuelRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new ApplicationDbContext(options);
        _repository = new FuelRepository(_context);
    }

    [Fact]
    public async Task GetActiveFuelsAsync_ReturnsOnlyActiveFuels()
    {
        // Arrange
        var activeFuel = new Fuel
        {
            FuelName = "Diesel",
            Unit = "lít",
            EmissionFactor = 2.68m,
            IsActive = true
        };

        var inactiveFuel = new Fuel
        {
            FuelName = "Old Fuel",
            Unit = "kg",
            EmissionFactor = 1.5m,
            IsActive = false
        };

        await _context.Fuels.AddRangeAsync(activeFuel, inactiveFuel);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetActiveFuelsAsync();

        // Assert
        Assert.Single(result);
        Assert.Equal("Diesel", result.First().FuelName);
    }

    [Fact]
    public async Task GetByNameAsync_ReturnsFuelWithMatchingName()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelName = "Gasoline",
            Unit = "lít",
            EmissionFactor = 2.31m,
            IsActive = true
        };

        await _context.Fuels.AddAsync(fuel);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByNameAsync("Gasoline");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Gasoline", result.FuelName);
        Assert.Equal(2.31m, result.EmissionFactor);
    }

    [Fact]
    public async Task GetByNameAsync_ReturnsNullWhenNotFound()
    {
        // Act
        var result = await _repository.GetByNameAsync("NonExistent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetEmissionFactorHistoryAsync_ReturnsAllVersionsOrderedByVersionDesc()
    {
        // Arrange
        var fuel1 = new Fuel
        {
            FuelName = "Natural Gas",
            Unit = "m³",
            EmissionFactor = 1.9m,
            Version = 1,
            EffectiveDate = new DateTime(2023, 1, 1)
        };

        var fuel2 = new Fuel
        {
            FuelName = "Natural Gas",
            Unit = "m³",
            EmissionFactor = 2.0m,
            Version = 2,
            EffectiveDate = new DateTime(2024, 1, 1)
        };

        var fuel3 = new Fuel
        {
            FuelName = "Natural Gas",
            Unit = "m³",
            EmissionFactor = 2.1m,
            Version = 3,
            EffectiveDate = new DateTime(2024, 6, 1)
        };

        await _context.Fuels.AddRangeAsync(fuel1, fuel2, fuel3);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetEmissionFactorHistoryAsync("Natural Gas");

        // Assert
        Assert.Equal(3, result.Count());
        var versions = result.Select(f => f.Version).ToList();
        Assert.Equal(new[] { 3, 2, 1 }, versions);
    }

    [Fact]
    public async Task GetEmissionFactorHistoryAsync_ReturnsEmptyWhenFuelNotFound()
    {
        // Act
        var result = await _repository.GetEmissionFactorHistoryAsync("NonExistent");

        // Assert
        Assert.Empty(result);
    }

    [Fact]
    public async Task AddAsync_AddsFuelSuccessfully()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelName = "LPG",
            Unit = "kg",
            EmissionFactor = 3.0m,
            IsActive = true
        };

        // Act
        var result = await _repository.AddAsync(fuel);

        // Assert
        Assert.NotEqual(0, result.FuelId);
        var savedFuel = await _context.Fuels.FindAsync(result.FuelId);
        Assert.NotNull(savedFuel);
        Assert.Equal("LPG", savedFuel.FuelName);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFuelSuccessfully()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelName = "Coal",
            Unit = "kg",
            EmissionFactor = 2.5m,
            IsActive = true
        };

        await _context.Fuels.AddAsync(fuel);
        await _context.SaveChangesAsync();

        // Act
        fuel.EmissionFactor = 2.8m;
        fuel.Version = 2;
        await _repository.UpdateAsync(fuel);

        // Assert
        var updatedFuel = await _context.Fuels.FindAsync(fuel.FuelId);
        Assert.NotNull(updatedFuel);
        Assert.Equal(2.8m, updatedFuel.EmissionFactor);
        Assert.Equal(2, updatedFuel.Version);
    }

    [Fact]
    public async Task DeleteAsync_DeletesFuelSuccessfully()
    {
        // Arrange
        var fuel = new Fuel
        {
            FuelName = "Test Fuel",
            Unit = "kg",
            EmissionFactor = 1.0m,
            IsActive = true
        };

        await _context.Fuels.AddAsync(fuel);
        await _context.SaveChangesAsync();
        var fuelId = fuel.FuelId;

        // Act
        await _repository.DeleteAsync(fuel);

        // Assert
        var deletedFuel = await _context.Fuels.FindAsync(fuelId);
        Assert.Null(deletedFuel);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
    }
}
