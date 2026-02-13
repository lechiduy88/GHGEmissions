namespace GHGEmissions.Core.Configuration;

/// <summary>
/// JWT authentication settings
/// </summary>
public class JwtSettings
{
    /// <summary>
    /// Secret key for signing JWT tokens (minimum 32 characters recommended)
    /// </summary>
    public string Key { get; set; } = string.Empty;

    /// <summary>
    /// Token issuer (typically the API name)
    /// </summary>
    public string Issuer { get; set; } = string.Empty;

    /// <summary>
    /// Token audience (typically the client application name)
    /// </summary>
    public string Audience { get; set; } = string.Empty;

    /// <summary>
    /// Token expiration time in minutes
    /// </summary>
    public int ExpiryInMinutes { get; set; } = 60;
}
