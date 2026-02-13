using GHGEmissions.Core.Constants;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class RoleConstantsTests
{
    [Fact]
    public void RoleConstants_Should_Have_DataEntryClerk()
    {
        // Assert
        Assert.Equal("Nhập liệu viên", RoleConstants.DataEntryClerk);
    }

    [Fact]
    public void RoleConstants_Should_Have_Verifier()
    {
        // Assert
        Assert.Equal("Kiểm định viên", RoleConstants.Verifier);
    }

    [Fact]
    public void RoleConstants_Should_Have_Administrator()
    {
        // Assert
        Assert.Equal("Quản trị viên", RoleConstants.Administrator);
    }

    [Fact]
    public void AllRoles_Should_Contain_Three_Roles()
    {
        // Assert
        Assert.Equal(3, RoleConstants.AllRoles.Length);
    }

    [Fact]
    public void AllRoles_Should_Contain_All_Role_Names()
    {
        // Assert
        Assert.Contains(RoleConstants.DataEntryClerk, RoleConstants.AllRoles);
        Assert.Contains(RoleConstants.Verifier, RoleConstants.AllRoles);
        Assert.Contains(RoleConstants.Administrator, RoleConstants.AllRoles);
    }
}
