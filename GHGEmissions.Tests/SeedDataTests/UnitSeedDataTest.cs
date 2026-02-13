using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace GHGEmissions.Tests.SeedDataTests;

public class UnitSeedDataTest
{
    [Fact]
    public void UnitSeedData_Should_Contain_12_Units()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Units")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var units = context.Units.ToList();

        // Assert
        Assert.Equal(12, units.Count);
    }

    [Fact]
    public void UnitSeedData_Should_Have_Mass_Units()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_MassUnits")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var massUnits = context.Units
            .Where(u => u.UnitName == "kg" || u.UnitName == "tấn" || u.UnitName == "tấn-km")
            .ToList();

        // Assert
        Assert.Equal(3, massUnits.Count);
        Assert.Contains(massUnits, u => u.UnitName == "kg");
        Assert.Contains(massUnits, u => u.UnitName == "tấn");
        Assert.Contains(massUnits, u => u.UnitName == "tấn-km");
    }

    [Fact]
    public void UnitSeedData_Should_Have_Volume_Units()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_VolumeUnits")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var volumeUnits = context.Units
            .Where(u => u.UnitName == "lít" || u.UnitName == "m³" || u.UnitName == "Nm³")
            .ToList();

        // Assert
        Assert.Equal(3, volumeUnits.Count);
        Assert.Contains(volumeUnits, u => u.UnitName == "lít");
        Assert.Contains(volumeUnits, u => u.UnitName == "m³");
        Assert.Contains(volumeUnits, u => u.UnitName == "Nm³");
    }

    [Fact]
    public void UnitSeedData_Should_Have_Energy_Units()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_EnergyUnits")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var energyUnits = context.Units
            .Where(u => u.UnitName == "kWh" || u.UnitName == "MWh" || u.UnitName == "GJ" || u.UnitName == "TJ")
            .ToList();

        // Assert
        Assert.Equal(4, energyUnits.Count);
        Assert.Contains(energyUnits, u => u.UnitName == "kWh");
        Assert.Contains(energyUnits, u => u.UnitName == "MWh");
        Assert.Contains(energyUnits, u => u.UnitName == "GJ");
        Assert.Contains(energyUnits, u => u.UnitName == "TJ");
    }

    [Fact]
    public void UnitSeedData_Should_Have_Distance_Unit()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_DistanceUnit")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var distanceUnit = context.Units.FirstOrDefault(u => u.UnitName == "km");

        // Assert
        Assert.NotNull(distanceUnit);
        Assert.Equal("km", distanceUnit.UnitName);
        Assert.Contains("khoảng cách", distanceUnit.Description?.ToLower());
    }

    [Fact]
    public void UnitSeedData_Should_Have_Steam_Unit()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_SteamUnit")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var steamUnit = context.Units.FirstOrDefault(u => u.UnitName == "tấn hơi");

        // Assert
        Assert.NotNull(steamUnit);
        Assert.Equal("tấn hơi", steamUnit.UnitName);
        Assert.Contains("hơi", steamUnit.Description?.ToLower());
    }

    [Fact]
    public void UnitSeedData_All_Units_Should_Be_Active()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_ActiveUnits")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var units = context.Units.ToList();

        // Assert
        Assert.All(units, u => Assert.True(u.IsActive));
    }

    [Fact]
    public void UnitSeedData_All_Units_Should_Have_Descriptions()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_UnitDescriptions")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var units = context.Units.ToList();

        // Assert
        Assert.All(units, u => Assert.False(string.IsNullOrEmpty(u.Description)));
    }

    [Fact]
    public void UnitSeedData_Should_Have_Correct_CreatedAt_Date()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_UnitDates")
            .Options;
        var expectedDate = new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var units = context.Units.ToList();

        // Assert
        Assert.All(units, u => Assert.Equal(expectedDate, u.CreatedAt));
    }

    [Fact]
    public void UnitSeedData_Should_Have_Unique_UnitNames()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_UniqueUnitNames")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        var units = context.Units.ToList();
        var uniqueNames = units.Select(u => u.UnitName).Distinct().ToList();

        // Assert
        Assert.Equal(units.Count, uniqueNames.Count);
    }

    [Fact]
    public void UnitSeedData_Should_Have_Required_Units_For_Scope1()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope1Units")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        
        // Scope 1 requires: kg, tấn, lít, m³ for fuels
        var requiredUnits = new[] { "kg", "tấn", "lít", "m³", "km" };
        var units = context.Units.Where(u => requiredUnits.Contains(u.UnitName)).ToList();

        // Assert
        Assert.Equal(5, units.Count);
    }

    [Fact]
    public void UnitSeedData_Should_Have_Required_Units_For_Scope2()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope2Units")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        
        // Scope 2 requires: kWh (electricity), GJ/tấn hơi (steam), GJ/MWh (heat)
        var requiredUnits = new[] { "kWh", "MWh", "GJ", "tấn hơi" };
        var units = context.Units.Where(u => requiredUnits.Contains(u.UnitName)).ToList();

        // Assert
        Assert.Equal(4, units.Count);
    }

    [Fact]
    public void UnitSeedData_Should_Have_Required_Units_For_Scope3()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Scope3Units")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        
        // Scope 3 requires: tấn-km (transportation), km
        var requiredUnits = new[] { "tấn-km", "km" };
        var units = context.Units.Where(u => requiredUnits.Contains(u.UnitName)).ToList();

        // Assert
        Assert.Equal(2, units.Count);
    }

    [Fact]
    public void UnitSeedData_Should_Comply_With_Requirement_5_3()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestDb_Requirement53")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        context.Database.EnsureCreated();
        
        // Requirement 5.3 specifies these units must be supported
        var requiredBySpec = new[] { "kg", "lít", "kWh", "tấn", "GJ" };
        var units = context.Units.Where(u => requiredBySpec.Contains(u.UnitName)).ToList();

        // Assert
        Assert.Equal(5, units.Count);
        Assert.Contains(units, u => u.UnitName == "kg");
        Assert.Contains(units, u => u.UnitName == "lít");
        Assert.Contains(units, u => u.UnitName == "kWh");
        Assert.Contains(units, u => u.UnitName == "tấn");
        Assert.Contains(units, u => u.UnitName == "GJ");
    }
}
