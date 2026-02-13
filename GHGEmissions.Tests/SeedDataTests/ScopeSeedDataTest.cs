using Microsoft.EntityFrameworkCore;
using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Core.Entities;
using Xunit;

namespace GHGEmissions.Tests.SeedDataTests;

public class ScopeSeedDataTest
{
    [Fact]
    public async Task SeedData_Should_Contain_Three_Scopes()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestScopeSeedData")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var scopes = await context.Scopes.OrderBy(s => s.DisplayOrder).ToListAsync();

        // Assert
        Assert.Equal(3, scopes.Count);
        
        // Verify Scope 1
        Assert.Equal(1, scopes[0].ScopeId);
        Assert.Equal("Phạm vi 1", scopes[0].ScopeName);
        Assert.Contains("Phát thải trực tiếp", scopes[0].Description);
        Assert.Equal("fire", scopes[0].Icon);
        Assert.Equal(1, scopes[0].DisplayOrder);
        
        // Verify Scope 2
        Assert.Equal(2, scopes[1].ScopeId);
        Assert.Equal("Phạm vi 2", scopes[1].ScopeName);
        Assert.Contains("Phát thải gián tiếp từ năng lượng mua vào", scopes[1].Description);
        Assert.Equal("bolt", scopes[1].Icon);
        Assert.Equal(2, scopes[1].DisplayOrder);
        
        // Verify Scope 3
        Assert.Equal(3, scopes[2].ScopeId);
        Assert.Equal("Phạm vi 3", scopes[2].ScopeName);
        Assert.Contains("Phát thải gián tiếp khác trong chuỗi giá trị", scopes[2].Description);
        Assert.Equal("global", scopes[2].Icon);
        Assert.Equal(3, scopes[2].DisplayOrder);
    }
    
    [Fact]
    public async Task SeedData_Scopes_Should_Have_Correct_Names()
    {
        // Arrange
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(databaseName: "TestScopeNames")
            .Options;

        // Act
        using var context = new ApplicationDbContext(options);
        await context.Database.EnsureCreatedAsync();
        var scopeNames = await context.Scopes
            .OrderBy(s => s.DisplayOrder)
            .Select(s => s.ScopeName)
            .ToListAsync();

        // Assert
        Assert.Collection(scopeNames,
            name => Assert.Equal("Phạm vi 1", name),
            name => Assert.Equal("Phạm vi 2", name),
            name => Assert.Equal("Phạm vi 3", name)
        );
    }
}
