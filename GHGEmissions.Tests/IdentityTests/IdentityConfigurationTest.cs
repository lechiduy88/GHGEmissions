using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using GHGEmissions.Core.Entities;
using GHGEmissions.Infrastructure.Data;
using Xunit;

namespace GHGEmissions.Tests.IdentityTests;

public class IdentityConfigurationTest
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;

    public IdentityConfigurationTest()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase("TestIdentityDb"));

        // Add logging
        services.AddLogging();

        // Configure Identity
        services.AddIdentity<User, IdentityRole<int>>(options =>
        {
            options.Password.RequireDigit = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireUppercase = true;
            options.Password.RequireNonAlphanumeric = true;
            options.Password.RequiredLength = 8;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<ApplicationDbContext>();
        _context.Database.EnsureCreated();
    }

    [Fact]
    public async Task IdentityRoles_ShouldBeSeeded()
    {
        // Arrange & Act
        var roles = await _context.Roles.ToListAsync();

        // Assert
        Assert.Equal(3, roles.Count);
        Assert.Contains(roles, r => r.Name == "Nhập liệu viên");
        Assert.Contains(roles, r => r.Name == "Kiểm định viên");
        Assert.Contains(roles, r => r.Name == "Quản trị viên");
    }

    [Fact]
    public async Task UserManager_ShouldCreateUserWithPassword()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        // Act
        var result = await userManager.CreateAsync(user, "Test@123");

        // Assert
        Assert.True(result.Succeeded);
        Assert.NotEqual(0, user.Id);
    }

    [Fact]
    public async Task UserManager_ShouldEnforcePasswordPolicy()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "weakpassuser",
            Email = "weak@example.com",
            FullName = "Weak Password User",
            IsActive = true
        };

        // Act
        var result = await userManager.CreateAsync(user, "weak");

        // Assert
        Assert.False(result.Succeeded);
        Assert.Contains(result.Errors, e => e.Code.Contains("Password"));
    }

    [Fact]
    public async Task UserManager_ShouldAssignRoleToUser()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "roleuser",
            Email = "role@example.com",
            FullName = "Role User",
            IsActive = true
        };

        await userManager.CreateAsync(user, "Test@123");

        // Act
        var result = await userManager.AddToRoleAsync(user, "Nhập liệu viên");

        // Assert
        Assert.True(result.Succeeded);
        var roles = await userManager.GetRolesAsync(user);
        Assert.Contains("Nhập liệu viên", roles);
    }
}
