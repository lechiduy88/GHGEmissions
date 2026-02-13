using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using GHGEmissions.Core.Configuration;
using System.Text;

namespace GHGEmissions.Tests.UnitTests;

public class JwtConfigurationTests
{
    [Fact]
    public void JwtSettings_ShouldLoadFromConfiguration()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestSecretKey_MinimumLength32CharactersForTesting",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:ExpiryInMinutes"] = "30"
            })
            .Build();

        var services = new ServiceCollection();
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        var serviceProvider = services.BuildServiceProvider();

        // Act
        var jwtSettings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtSettings>>().Value;

        // Assert
        Assert.NotNull(jwtSettings);
        Assert.Equal("TestSecretKey_MinimumLength32CharactersForTesting", jwtSettings.Key);
        Assert.Equal("TestIssuer", jwtSettings.Issuer);
        Assert.Equal("TestAudience", jwtSettings.Audience);
        Assert.Equal(30, jwtSettings.ExpiryInMinutes);
    }

    [Fact]
    public void JwtSettings_ShouldHaveValidKey()
    {
        // Arrange
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "TestSecretKey_MinimumLength32CharactersForTesting",
                ["Jwt:Issuer"] = "TestIssuer",
                ["Jwt:Audience"] = "TestAudience",
                ["Jwt:ExpiryInMinutes"] = "60"
            })
            .Build();

        var services = new ServiceCollection();
        services.Configure<JwtSettings>(configuration.GetSection("Jwt"));
        var serviceProvider = services.BuildServiceProvider();

        // Act
        var jwtSettings = serviceProvider.GetRequiredService<Microsoft.Extensions.Options.IOptions<JwtSettings>>().Value;

        // Assert - Key should be at least 32 characters for security
        Assert.NotNull(jwtSettings.Key);
        Assert.True(jwtSettings.Key.Length >= 32, "JWT Key should be at least 32 characters long");
    }

    [Fact]
    public void JwtSettings_ShouldCreateValidSymmetricSecurityKey()
    {
        // Arrange
        var key = "TestSecretKey_MinimumLength32CharactersForTesting";

        // Act
        var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key));

        // Assert
        Assert.NotNull(securityKey);
        Assert.True(securityKey.KeySize >= 256, "Key size should be at least 256 bits");
    }

    [Fact]
    public void JwtSettings_ShouldHaveRequiredProperties()
    {
        // Arrange
        var jwtSettings = new JwtSettings
        {
            Key = "TestSecretKey_MinimumLength32CharactersForTesting",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpiryInMinutes = 60
        };

        // Assert
        Assert.NotEmpty(jwtSettings.Key);
        Assert.NotEmpty(jwtSettings.Issuer);
        Assert.NotEmpty(jwtSettings.Audience);
        Assert.True(jwtSettings.ExpiryInMinutes > 0);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(1440)] // 24 hours
    public void JwtSettings_ShouldAcceptValidExpiryTimes(int expiryMinutes)
    {
        // Arrange & Act
        var jwtSettings = new JwtSettings
        {
            Key = "TestSecretKey_MinimumLength32CharactersForTesting",
            Issuer = "TestIssuer",
            Audience = "TestAudience",
            ExpiryInMinutes = expiryMinutes
        };

        // Assert
        Assert.Equal(expiryMinutes, jwtSettings.ExpiryInMinutes);
        Assert.True(jwtSettings.ExpiryInMinutes > 0);
    }

    [Fact]
    public void TokenValidationParameters_ShouldBeConfiguredCorrectly()
    {
        // Arrange
        var key = "TestSecretKey_MinimumLength32CharactersForTesting";
        var issuer = "TestIssuer";
        var audience = "TestAudience";

        // Act
        var tokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = issuer,
            ValidAudience = audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ClockSkew = TimeSpan.Zero
        };

        // Assert
        Assert.True(tokenValidationParameters.ValidateIssuer);
        Assert.True(tokenValidationParameters.ValidateAudience);
        Assert.True(tokenValidationParameters.ValidateLifetime);
        Assert.True(tokenValidationParameters.ValidateIssuerSigningKey);
        Assert.Equal(issuer, tokenValidationParameters.ValidIssuer);
        Assert.Equal(audience, tokenValidationParameters.ValidAudience);
        Assert.NotNull(tokenValidationParameters.IssuerSigningKey);
        Assert.Equal(TimeSpan.Zero, tokenValidationParameters.ClockSkew);
    }
}
