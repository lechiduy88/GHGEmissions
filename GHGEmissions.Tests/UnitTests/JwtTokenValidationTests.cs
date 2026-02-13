using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

/// <summary>
/// Unit tests for JWT token validation logic
/// </summary>
public class JwtTokenValidationTests
{
    private const string SecretKey = "YourSecretKeyHere_ChangeInProduction_MinimumLength32Characters";
    private const string Issuer = "GHGEmissionsAPI";
    private const string Audience = "GHGEmissionsClient";

    private TokenValidationParameters GetTokenValidationParameters()
    {
        return new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = Issuer,
            ValidAudience = Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey)),
            ClockSkew = TimeSpan.Zero
        };
    }

    private string GenerateToken(
        string userId, 
        string userName, 
        string email, 
        string role, 
        DateTime? expires = null)
    {
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, userId),
            new Claim(ClaimTypes.Name, userName),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString())
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires ?? DateTime.UtcNow.AddMinutes(60),
            Issuer = Issuer,
            Audience = Audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }

    [Fact]
    public void ValidateToken_WithValidToken_ReturnsValidPrincipal()
    {
        // Arrange
        var token = GenerateToken("1", "testuser", "test@example.com", "Nhập liệu viên");
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act
        var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

        // Assert
        Assert.NotNull(principal);
        Assert.NotNull(validatedToken);
        Assert.IsType<JwtSecurityToken>(validatedToken);
        
        var userId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var userName = principal.FindFirst(ClaimTypes.Name)?.Value;
        var email = principal.FindFirst(ClaimTypes.Email)?.Value;
        var role = principal.FindFirst(ClaimTypes.Role)?.Value;

        Assert.Equal("1", userId);
        Assert.Equal("testuser", userName);
        Assert.Equal("test@example.com", email);
        Assert.Equal("Nhập liệu viên", role);
    }

    [Fact]
    public void ValidateToken_WithExpiredToken_ThrowsSecurityTokenExpiredException()
    {
        // Arrange
        // Create a token that expires immediately
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "testuser"),
            new Claim(ClaimTypes.Email, "test@example.com"),
            new Claim(ClaimTypes.Role, "Nhập liệu viên")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var now = DateTime.UtcNow;
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            NotBefore = now.AddMinutes(-20),
            Expires = now.AddMinutes(-10), // Expired 10 minutes ago
            Issuer = Issuer,
            Audience = Audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<SecurityTokenExpiredException>(() =>
        {
            tokenHandler.ValidateToken(token, validationParameters, out _);
        });
    }

    [Fact]
    public void ValidateToken_WithInvalidSignature_ThrowsSecurityTokenInvalidSignatureException()
    {
        // Arrange
        var token = GenerateToken("1", "testuser", "test@example.com", "Nhập liệu viên");
        
        // Tamper with the token by changing the last character
        var tamperedToken = token.Substring(0, token.Length - 1) + "X";
        
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<SecurityTokenInvalidSignatureException>(() =>
        {
            tokenHandler.ValidateToken(tamperedToken, validationParameters, out _);
        });
    }

    [Fact]
    public void ValidateToken_WithWrongIssuer_ThrowsSecurityTokenInvalidIssuerException()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "testuser")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(60),
            Issuer = "WrongIssuer", // Wrong issuer
            Audience = Audience,
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<SecurityTokenInvalidIssuerException>(() =>
        {
            tokenHandler.ValidateToken(token, validationParameters, out _);
        });
    }

    [Fact]
    public void ValidateToken_WithWrongAudience_ThrowsSecurityTokenInvalidAudienceException()
    {
        // Arrange
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "testuser")
        };

        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(SecretKey));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(60),
            Issuer = Issuer,
            Audience = "WrongAudience", // Wrong audience
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.WriteToken(tokenHandler.CreateToken(tokenDescriptor));
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<SecurityTokenInvalidAudienceException>(() =>
        {
            tokenHandler.ValidateToken(token, validationParameters, out _);
        });
    }

    [Fact]
    public void ValidateToken_WithMalformedToken_ThrowsSecurityTokenMalformedException()
    {
        // Arrange
        var malformedToken = "this.is.not.a.valid.jwt.token";
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<SecurityTokenMalformedException>(() =>
        {
            tokenHandler.ValidateToken(malformedToken, validationParameters, out _);
        });
    }

    [Theory]
    [InlineData("Nhập liệu viên")]
    [InlineData("Kiểm định viên")]
    [InlineData("Quản trị viên")]
    public void ValidateToken_WithDifferentRoles_ExtractsRoleCorrectly(string role)
    {
        // Arrange
        var token = GenerateToken("1", "testuser", "test@example.com", role);
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act
        var principal = tokenHandler.ValidateToken(token, validationParameters, out _);

        // Assert
        var extractedRole = principal.FindFirst(ClaimTypes.Role)?.Value;
        Assert.Equal(role, extractedRole);
    }

    [Fact]
    public void ValidateToken_ExtractsAllClaimsCorrectly()
    {
        // Arrange
        var userId = "123";
        var userName = "testuser";
        var email = "test@example.com";
        var role = "Nhập liệu viên";
        
        var token = GenerateToken(userId, userName, email, role);
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act
        var principal = tokenHandler.ValidateToken(token, validationParameters, out _);

        // Assert
        Assert.Equal(userId, principal.FindFirst(ClaimTypes.NameIdentifier)?.Value);
        Assert.Equal(userName, principal.FindFirst(ClaimTypes.Name)?.Value);
        Assert.Equal(email, principal.FindFirst(ClaimTypes.Email)?.Value);
        Assert.Equal(role, principal.FindFirst(ClaimTypes.Role)?.Value);
        Assert.NotNull(principal.FindFirst(JwtRegisteredClaimNames.Jti)?.Value);
        Assert.NotNull(principal.FindFirst(JwtRegisteredClaimNames.Iat)?.Value);
    }

    [Fact]
    public void ValidateToken_WithTokenAboutToExpire_StillValid()
    {
        // Arrange - Token expires in 5 seconds
        var expiresIn5Seconds = DateTime.UtcNow.AddSeconds(5);
        var token = GenerateToken("1", "testuser", "test@example.com", "Nhập liệu viên", expiresIn5Seconds);
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act
        var principal = tokenHandler.ValidateToken(token, validationParameters, out var validatedToken);

        // Assert
        Assert.NotNull(principal);
        Assert.NotNull(validatedToken);
    }

    [Fact]
    public void ValidateToken_WithEmptyToken_ThrowsArgumentNullException()
    {
        // Arrange
        var emptyToken = string.Empty;
        var tokenHandler = new JwtSecurityTokenHandler();
        var validationParameters = GetTokenValidationParameters();

        // Act & Assert
        Assert.Throws<ArgumentNullException>(() =>
        {
            tokenHandler.ValidateToken(emptyToken, validationParameters, out _);
        });
    }
}
