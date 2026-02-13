using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Tests.SeedDataTests;

public class FuelSeedDataTest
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
    public void SeedData_Should_Contain_15_Fuels()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var fuelCount = context.Fuels.Count();

        // Assert
        Assert.Equal(15, fuelCount);
    }

    [Fact]
    public void SeedData_Should_Contain_All_Stationary_Combustion_Fuels()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var stationaryFuels = context.Fuels
            .Where(f => f.FuelId >= 1 && f.FuelId <= 6)
            .OrderBy(f => f.FuelId)
            .ToList();

        // Assert
        Assert.Equal(6, stationaryFuels.Count);
        Assert.Equal("Than", stationaryFuels[0].FuelName);
        Assert.Equal("Dầu FO", stationaryFuels[1].FuelName);
        Assert.Equal("Dầu DO", stationaryFuels[2].FuelName);
        Assert.Equal("Khí tự nhiên", stationaryFuels[3].FuelName);
        Assert.Equal("LPG - Cố định", stationaryFuels[4].FuelName);
        Assert.Equal("Biomass", stationaryFuels[5].FuelName);
    }

    [Fact]
    public void SeedData_Should_Contain_All_Mobile_Combustion_Fuels()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var mobileFuels = context.Fuels
            .Where(f => f.FuelId >= 7 && f.FuelId <= 10)
            .OrderBy(f => f.FuelId)
            .ToList();

        // Assert
        Assert.Equal(4, mobileFuels.Count);
        Assert.Equal("Xăng", mobileFuels[0].FuelName);
        Assert.Equal("Dầu Diesel", mobileFuels[1].FuelName);
        Assert.Equal("LPG - Di động", mobileFuels[2].FuelName);
        Assert.Equal("CNG", mobileFuels[3].FuelName);
    }

    [Fact]
    public void SeedData_Should_Contain_All_Purchased_Energy_Fuels()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var energyFuels = context.Fuels
            .Where(f => f.FuelId >= 11 && f.FuelId <= 15)
            .OrderBy(f => f.FuelId)
            .ToList();

        // Assert
        Assert.Equal(5, energyFuels.Count);
        Assert.Equal("Điện", energyFuels[0].FuelName);
        Assert.Equal("Hơi", energyFuels[1].FuelName);
        Assert.Equal("Hơi (GJ)", energyFuels[2].FuelName);
        Assert.Equal("Nhiệt", energyFuels[3].FuelName);
        Assert.Equal("Nhiệt (MWh)", energyFuels[4].FuelName);
    }

    [Fact]
    public void SeedData_All_Fuels_Should_Have_Positive_Emission_Factors()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var fuels = context.Fuels.ToList();

        // Assert
        Assert.All(fuels, fuel => Assert.True(fuel.EmissionFactor > 0, 
            $"Fuel {fuel.FuelName} has non-positive emission factor: {fuel.EmissionFactor}"));
    }

    [Fact]
    public void SeedData_All_Fuels_Should_Have_Required_Fields()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var fuels = context.Fuels.ToList();

        // Assert
        Assert.All(fuels, fuel =>
        {
            Assert.NotEmpty(fuel.FuelName);
            Assert.NotEmpty(fuel.Unit);
            Assert.True(fuel.EmissionFactor > 0);
            Assert.NotNull(fuel.SourceReference);
            Assert.NotEmpty(fuel.SourceReference);
            Assert.True(fuel.Version >= 1);
            Assert.True(fuel.IsActive);
        });
    }

    [Fact]
    public void SeedData_Coal_Should_Have_Correct_Properties()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var coal = context.Fuels.FirstOrDefault(f => f.FuelId == 1);

        // Assert
        Assert.NotNull(coal);
        Assert.Equal("Than", coal.FuelName);
        Assert.Equal("tấn", coal.Unit);
        Assert.Equal(2419.00m, coal.EmissionFactor);
        Assert.Contains("IPCC", coal.SourceReference);
        Assert.Equal(1, coal.Version);
        Assert.True(coal.IsActive);
    }

    [Fact]
    public void SeedData_Gasoline_Should_Have_Correct_Properties()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var gasoline = context.Fuels.FirstOrDefault(f => f.FuelId == 7);

        // Assert
        Assert.NotNull(gasoline);
        Assert.Equal("Xăng", gasoline.FuelName);
        Assert.Equal("lít", gasoline.Unit);
        Assert.Equal(2.31m, gasoline.EmissionFactor);
        Assert.Contains("GHG Protocol", gasoline.SourceReference);
        Assert.Equal(1, gasoline.Version);
        Assert.True(gasoline.IsActive);
    }

    [Fact]
    public void SeedData_Electricity_Should_Have_Correct_Properties()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var electricity = context.Fuels.FirstOrDefault(f => f.FuelId == 11);

        // Assert
        Assert.NotNull(electricity);
        Assert.Equal("Điện", electricity.FuelName);
        Assert.Equal("kWh", electricity.Unit);
        Assert.Equal(0.85m, electricity.EmissionFactor);
        Assert.Contains("Vietnam", electricity.SourceReference);
        Assert.Equal(1, electricity.Version);
        Assert.True(electricity.IsActive);
    }

    [Fact]
    public void SeedData_Biomass_Should_Have_Near_Zero_Emission_Factor()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var biomass = context.Fuels.FirstOrDefault(f => f.FuelId == 6);

        // Assert
        Assert.NotNull(biomass);
        Assert.Equal("Biomass", biomass.FuelName);
        Assert.Equal("kg", biomass.Unit);
        Assert.Equal(0.01m, biomass.EmissionFactor); // Near zero to satisfy positive constraint
        Assert.Contains("carbon neutral", biomass.SourceReference);
    }

    [Fact]
    public void SeedData_All_Fuels_Should_Have_Correct_Units()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act & Assert
        var coal = context.Fuels.First(f => f.FuelId == 1);
        Assert.Equal("tấn", coal.Unit);

        var fuelOil = context.Fuels.First(f => f.FuelId == 2);
        Assert.Equal("lít", fuelOil.Unit);

        var naturalGas = context.Fuels.First(f => f.FuelId == 4);
        Assert.Equal("m³", naturalGas.Unit);

        var lpg = context.Fuels.First(f => f.FuelId == 5);
        Assert.Equal("kg", lpg.Unit);

        var electricity = context.Fuels.First(f => f.FuelId == 11);
        Assert.Equal("kWh", electricity.Unit);

        var steam = context.Fuels.First(f => f.FuelId == 12);
        Assert.Equal("tấn hơi", steam.Unit);

        var steamGJ = context.Fuels.First(f => f.FuelId == 13);
        Assert.Equal("GJ", steamGJ.Unit);

        var heatMWh = context.Fuels.First(f => f.FuelId == 15);
        Assert.Equal("MWh", heatMWh.Unit);
    }

    [Fact]
    public void SeedData_All_Fuels_Should_Have_Version_1()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act
        var fuels = context.Fuels.ToList();

        // Assert
        Assert.All(fuels, fuel => Assert.Equal(1, fuel.Version));
    }

    [Fact]
    public void SeedData_All_Fuels_Should_Have_Same_Effective_Date()
    {
        // Arrange
        using var context = GetInMemoryDbContext();
        var expectedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        var fuels = context.Fuels.ToList();

        // Assert
        Assert.All(fuels, fuel => Assert.Equal(expectedDate, fuel.EffectiveDate));
    }

    [Fact]
    public void SeedData_Should_Support_All_Required_Fuel_Types_From_Requirements()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act - Check Requirement 5.3 compliance
        var fuelNames = context.Fuels.Select(f => f.FuelName).ToList();

        // Assert - Stationary combustion fuels
        Assert.Contains("Than", fuelNames);
        Assert.Contains("Dầu FO", fuelNames);
        Assert.Contains("Dầu DO", fuelNames);
        Assert.Contains("Khí tự nhiên", fuelNames);
        Assert.Contains("LPG - Cố định", fuelNames);
        Assert.Contains("Biomass", fuelNames);

        // Assert - Mobile combustion fuels
        Assert.Contains("Xăng", fuelNames);
        Assert.Contains("Dầu Diesel", fuelNames);
        Assert.Contains("LPG - Di động", fuelNames);
        Assert.Contains("CNG", fuelNames);

        // Assert - Purchased energy
        Assert.Contains("Điện", fuelNames);
        Assert.Contains("Hơi", fuelNames);
        Assert.Contains("Nhiệt", fuelNames);
    }

    [Fact]
    public void SeedData_Emission_Factors_Should_Be_Realistic()
    {
        // Arrange
        using var context = GetInMemoryDbContext();

        // Act & Assert - Check emission factors are within realistic ranges
        var coal = context.Fuels.First(f => f.FuelName == "Than");
        Assert.InRange(coal.EmissionFactor, 2000m, 3000m); // Coal: 2000-3000 kgCO2/ton

        var gasoline = context.Fuels.First(f => f.FuelName == "Xăng");
        Assert.InRange(gasoline.EmissionFactor, 2.0m, 2.5m); // Gasoline: 2.0-2.5 kgCO2/liter

        var diesel = context.Fuels.First(f => f.FuelName == "Dầu Diesel");
        Assert.InRange(diesel.EmissionFactor, 2.5m, 3.0m); // Diesel: 2.5-3.0 kgCO2/liter

        var electricity = context.Fuels.First(f => f.FuelName == "Điện");
        Assert.InRange(electricity.EmissionFactor, 0.5m, 1.5m); // Electricity: 0.5-1.5 kgCO2/kWh

        var naturalGas = context.Fuels.First(f => f.FuelName == "Khí tự nhiên");
        Assert.InRange(naturalGas.EmissionFactor, 1.5m, 2.5m); // Natural gas: 1.5-2.5 kgCO2/m3
    }
}
