namespace GHGEmissions.Core.Constants;

/// <summary>
/// Constants for the three user roles in the GHG Emissions Management System
/// </summary>
public static class RoleConstants
{
    /// <summary>
    /// Nhập liệu viên - Data Entry Clerk
    /// Can input emission activity data
    /// </summary>
    public const string DataEntryClerk = "Nhập liệu viên";

    /// <summary>
    /// Kiểm định viên - Verifier
    /// Can verify and validate emission data
    /// </summary>
    public const string Verifier = "Kiểm định viên";

    /// <summary>
    /// Quản trị viên - Administrator
    /// Has full system access and can manage master data
    /// </summary>
    public const string Administrator = "Quản trị viên";

    /// <summary>
    /// Get all role names
    /// </summary>
    public static readonly string[] AllRoles = new[]
    {
        DataEntryClerk,
        Verifier,
        Administrator
    };
}
