using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Configuration;
using GHGEmissions.Infrastructure.Data;
using Xunit;
using Microsoft.AspNetCore.Mvc;
using System.Net.Http.Headers;
using System.Security.Claims;

namespace GHGEmissions.Tests.IntegrationTests;

/// <summary>
/// Integration tests for JWT authentication and authorization
/// </summary>
public class JwtAuthenticationIntegrationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;
    private readonly AuthController _authController;
    private readonly TestAuthController _testAuthController;

    public JwtAuthenticationIntegrationTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"TestJwtAuthDb_{Guid.NewGuid()}"));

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

        // Configure JWT settings
        var jwtSettings = new JwtSettings
        {
            Key = "YourSecretKeyHere_ChangeInProduction_MinimumLength32Characters",
            Issuer = "GHGEmissionsAPI",
            Audience = "GHGEmissionsClient",
            ExpiryInMinutes = 60
        };
        services.AddSingleton(Options.Create(jwtSettings));

        _serviceProvider = services.BuildServiceProvider();
        _context = _serviceProvider.GetRequiredService<ApplicationDbContext>();
        _context.Database.EnsureCreated();

        // Seed roles for testing
        SeedRolesAsync().Wait();

        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var signInManager = _serviceProvider.GetRequiredService<SignInManager<User>>();
        var roleManager = _serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var authLogger = _serviceProvider.GetRequiredService<ILogger<AuthController>>();
        var testAuthLogger = _serviceProvider.GetRequiredService<ILogger<TestAuthController>>();
        var jwtSettingsOptions = _serviceProvider.GetRequiredService<IOptions<JwtSettings>>();

        _authController = new AuthController(userManager, signInManager, roleManager, authLogger, jwtSettingsOptions);
        _testAuthController = new TestAuthController(testAuthLogger);
    }

    private async Task SeedRolesAsync()
    {
        var roleManager = _serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        
        var roles = new[] { "Nhập liệu viên", "Kiểm định viên", "Quản trị viên" };
        
        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<int> { Name = roleName });
            }
        }
    }

    private async Task<string> CreateUserAndGetToken(string username, string email, string role)
    {
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = username,
            Email = email,
            FullName = $"Test User {username}",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, role);

        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = username,
            Password = "Test@123"
        };

        var loginResult = await _authController.Login(loginRequest);
        var okResult = loginResult.Result as OkObjectResult;
        var response = okResult?.Value as ApiResponseDto<LoginResponseDto>;
        
        return response?.Data?.Token ?? string.Empty;
    }

    private void SetAuthorizationHeader(string token)
    {
        // Simulate setting the Authorization header
        var claims = new List<Claim>();
        
        // In a real scenario, the middleware would parse the token
        // For testing, we'll manually create the claims principal
        // This is a simplified version - in production, the JWT middleware handles this
    }

    [Fact]
    public async Task Login_GeneratesValidJwtToken()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "jwtuser",
            Email = "jwt@example.com",
            FullName = "JWT User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Nhập liệu viên");

        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "jwtuser",
            Password = "Test@123"
        };

        // Act
        var result = await _authController.Login(loginRequest);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.NotNull(response.Data?.Token);
        Assert.NotEmpty(response.Data.Token);
        
        // Verify token has 3 parts (header.payload.signature)
        var tokenParts = response.Data.Token.Split('.');
        Assert.Equal(3, tokenParts.Length);
    }

    [Fact]
    public async Task GeneratedToken_ContainsCorrectClaims()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "claimsuser",
            Email = "claims@example.com",
            FullName = "Claims User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Kiểm định viên");

        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "claimsuser",
            Password = "Test@123"
        };

        // Act
        var result = await _authController.Login(loginRequest);
        var okResult = result.Result as OkObjectResult;
        var response = okResult?.Value as ApiResponseDto<LoginResponseDto>;
        var token = response?.Data?.Token;

        // Assert
        Assert.NotNull(token);
        
        // Parse the token to verify claims
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        
        // JWT uses short claim names by default
        Assert.Contains(jwtToken.Claims, c => c.Type == "nameid" || c.Type == ClaimTypes.NameIdentifier);
        Assert.Contains(jwtToken.Claims, c => c.Type == "unique_name" && c.Value == "claimsuser");
        Assert.Contains(jwtToken.Claims, c => c.Type == "email" && c.Value == "claims@example.com");
        Assert.Contains(jwtToken.Claims, c => c.Type == "role" && c.Value == "Kiểm định viên");
        Assert.Contains(jwtToken.Claims, c => c.Type == "jti"); // JWT ID
        Assert.Contains(jwtToken.Claims, c => c.Type == "iat"); // Issued At
    }

    [Fact]
    public async Task GeneratedToken_HasCorrectIssuerAndAudience()
    {
        // Arrange
        var token = await CreateUserAndGetToken("issueruser", "issuer@example.com", "Nhập liệu viên");

        // Act
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        Assert.Equal("GHGEmissionsAPI", jwtToken.Issuer);
        Assert.Contains("GHGEmissionsClient", jwtToken.Audiences);
    }

    [Fact]
    public async Task GeneratedToken_HasCorrectExpirationTime()
    {
        // Arrange
        var beforeLogin = DateTime.UtcNow;
        var token = await CreateUserAndGetToken("expiryuser", "expiry@example.com", "Nhập liệu viên");
        var afterLogin = DateTime.UtcNow;

        // Act
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        var expectedExpiry = beforeLogin.AddMinutes(60);
        var actualExpiry = jwtToken.ValidTo;
        
        // Allow 2 minute tolerance for test execution time
        Assert.InRange(actualExpiry, expectedExpiry.AddMinutes(-1), afterLogin.AddMinutes(61));
    }

    [Theory]
    [InlineData("Nhập liệu viên", "dataentry")]
    [InlineData("Kiểm định viên", "verifier")]
    [InlineData("Quản trị viên", "admin")]
    public async Task GeneratedToken_ContainsCorrectRoleForDifferentUsers(string role, string usernamePrefix)
    {
        // Arrange
        var username = $"{usernamePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
        var token = await CreateUserAndGetToken(username, $"{username}@example.com", role);

        // Act
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);

        // Assert
        var roleClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "role" || c.Type == ClaimTypes.Role);
        Assert.NotNull(roleClaim);
        Assert.Equal(role, roleClaim.Value);
    }

    [Fact]
    public async Task PublicEndpoint_AccessibleWithoutToken()
    {
        // Act
        var result = _testAuthController.PublicEndpoint();

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<object>>(okResult.Value);
        Assert.True(response.Success);
    }

    [Fact]
    public async Task MultipleTokens_ForSameUser_AreUnique()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "multitoken",
            Email = "multitoken@example.com",
            FullName = "Multi Token User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Nhập liệu viên");

        var loginRequest = new LoginRequestDto
        {
            UserNameOrEmail = "multitoken",
            Password = "Test@123"
        };

        // Act - Login twice
        var result1 = await _authController.Login(loginRequest);
        await Task.Delay(100); // Small delay to ensure different timestamps
        var result2 = await _authController.Login(loginRequest);

        // Assert
        var token1 = ((result1.Result as OkObjectResult)?.Value as ApiResponseDto<LoginResponseDto>)?.Data?.Token;
        var token2 = ((result2.Result as OkObjectResult)?.Value as ApiResponseDto<LoginResponseDto>)?.Data?.Token;

        Assert.NotNull(token1);
        Assert.NotNull(token2);
        Assert.NotEqual(token1, token2); // Tokens should be different due to different JTI and IAT
    }

    [Fact]
    public async Task Token_ContainsUniqueJti()
    {
        // Arrange
        var token1 = await CreateUserAndGetToken("jtiuser1", "jti1@example.com", "Nhập liệu viên");
        var token2 = await CreateUserAndGetToken("jtiuser2", "jti2@example.com", "Nhập liệu viên");

        // Act
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken1 = handler.ReadJwtToken(token1);
        var jwtToken2 = handler.ReadJwtToken(token2);

        var jti1 = jwtToken1.Claims.FirstOrDefault(c => c.Type == "jti")?.Value;
        var jti2 = jwtToken2.Claims.FirstOrDefault(c => c.Type == "jti")?.Value;

        // Assert
        Assert.NotNull(jti1);
        Assert.NotNull(jti2);
        Assert.NotEqual(jti1, jti2);
    }

    [Fact]
    public async Task Token_ContainsIssuedAtTimestamp()
    {
        // Arrange
        var beforeToken = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var token = await CreateUserAndGetToken("iatuser", "iat@example.com", "Nhập liệu viên");
        var afterToken = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        // Act
        var handler = new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler();
        var jwtToken = handler.ReadJwtToken(token);
        var iatClaim = jwtToken.Claims.FirstOrDefault(c => c.Type == "iat")?.Value;

        // Assert
        Assert.NotNull(iatClaim);
        var iat = long.Parse(iatClaim);
        Assert.InRange(iat, beforeToken, afterToken);
    }

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _serviceProvider.Dispose();
    }
}
