using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using GHGEmissions.API.Controllers;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Configuration;
using Xunit;

namespace GHGEmissions.Tests.UnitTests;

public class AuthControllerTests
{
    private readonly Mock<UserManager<User>> _userManagerMock;
    private readonly Mock<SignInManager<User>> _signInManagerMock;
    private readonly Mock<RoleManager<IdentityRole<int>>> _roleManagerMock;
    private readonly Mock<ILogger<AuthController>> _loggerMock;
    private readonly Mock<IOptions<JwtSettings>> _jwtSettingsMock;
    private readonly AuthController _controller;

    public AuthControllerTests()
    {
        // Setup UserManager mock
        var userStore = new Mock<IUserStore<User>>();
        _userManagerMock = new Mock<UserManager<User>>(
            userStore.Object, null, null, null, null, null, null, null, null);

        // Setup SignInManager mock
        var contextAccessor = new Mock<Microsoft.AspNetCore.Http.IHttpContextAccessor>();
        var claimsFactory = new Mock<IUserClaimsPrincipalFactory<User>>();
        _signInManagerMock = new Mock<SignInManager<User>>(
            _userManagerMock.Object,
            contextAccessor.Object,
            claimsFactory.Object,
            null, null, null, null);

        // Setup RoleManager mock
        var roleStore = new Mock<IRoleStore<IdentityRole<int>>>();
        _roleManagerMock = new Mock<RoleManager<IdentityRole<int>>>(
            roleStore.Object, null, null, null, null);

        _loggerMock = new Mock<ILogger<AuthController>>();

        // Setup JwtSettings mock
        _jwtSettingsMock = new Mock<IOptions<JwtSettings>>();
        _jwtSettingsMock.Setup(x => x.Value).Returns(new JwtSettings
        {
            Key = "YourSecretKeyHere_ChangeInProduction_MinimumLength32Characters",
            Issuer = "GHGEmissionsAPI",
            Audience = "GHGEmissionsClient",
            ExpiryInMinutes = 60
        });

        _controller = new AuthController(
            _userManagerMock.Object,
            _signInManagerMock.Object,
            _roleManagerMock.Object,
            _loggerMock.Object,
            _jwtSettingsMock.Object);
    }

    [Fact]
    public async Task Register_WithValidData_ReturnsOkResult()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = "Nhập liệu viên"
        };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<User>(), request.Password))
            .ReturnsAsync(IdentityResult.Success)
            .Callback<User, string>((user, _) => user.Id = 1);
        _userManagerMock.Setup(x => x.AddToRoleAsync(It.IsAny<User>(), request.Role))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Đăng ký người dùng thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(request.UserName, response.Data.UserName);
        Assert.Equal(request.Email, response.Data.Email);
        Assert.Equal(request.Role, response.Data.Role);
    }

    [Fact]
    public async Task Register_WithInvalidRole_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = "InvalidRole"
        };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(false);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Vai trò không hợp lệ", response.Message);
    }

    [Fact]
    public async Task Register_WithExistingUsername_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "existinguser",
            Email = "test@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = "Nhập liệu viên"
        };

        var existingUser = new User { UserName = request.UserName };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync(existingUser);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Tên đăng nhập đã tồn tại", response.Message);
    }

    [Fact]
    public async Task Register_WithExistingEmail_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "existing@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = "Nhập liệu viên"
        };

        var existingUser = new User { Email = request.Email };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync(existingUser);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Email đã tồn tại", response.Message);
    }

    [Fact]
    public async Task Register_WithWeakPassword_ReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "weak",
            FullName = "Test User",
            Role = "Nhập liệu viên"
        };

        var identityErrors = new[]
        {
            new IdentityError { Code = "PasswordTooShort", Description = "Mật khẩu quá ngắn" }
        };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<User>(), request.Password))
            .ReturnsAsync(IdentityResult.Failed(identityErrors));

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Đăng ký thất bại", response.Message);
        Assert.Contains("Mật khẩu quá ngắn", response.Errors);
    }

    [Fact]
    public async Task Register_WhenRoleAssignmentFails_DeletesUserAndReturnsBadRequest()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = "Nhập liệu viên"
        };

        var identityErrors = new[]
        {
            new IdentityError { Code = "RoleError", Description = "Không thể gán vai trò" }
        };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(request.Role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<User>(), request.Password))
            .ReturnsAsync(IdentityResult.Success)
            .Callback<User, string>((user, _) => user.Id = 1);
        _userManagerMock.Setup(x => x.AddToRoleAsync(It.IsAny<User>(), request.Role))
            .ReturnsAsync(IdentityResult.Failed(identityErrors));
        _userManagerMock.Setup(x => x.DeleteAsync(It.IsAny<User>()))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Gán vai trò thất bại", response.Message);
        _userManagerMock.Verify(x => x.DeleteAsync(It.IsAny<User>()), Times.Once);
    }

    [Theory]
    [InlineData("Nhập liệu viên")]
    [InlineData("Kiểm định viên")]
    [InlineData("Quản trị viên")]
    public async Task Register_WithAllValidRoles_ReturnsOkResult(string role)
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "testuser",
            Email = "test@example.com",
            Password = "Test@123",
            FullName = "Test User",
            Role = role
        };

        _roleManagerMock.Setup(x => x.RoleExistsAsync(role))
            .ReturnsAsync(true);
        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserName))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.Email))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.CreateAsync(It.IsAny<User>(), request.Password))
            .ReturnsAsync(IdentityResult.Success)
            .Callback<User, string>((user, _) => user.Id = 1);
        _userManagerMock.Setup(x => x.AddToRoleAsync(It.IsAny<User>(), role))
            .ReturnsAsync(IdentityResult.Success);

        // Act
        var result = await _controller.Register(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(role, response.Data?.Role);
    }

    #region Login Tests

    [Fact]
    public async Task Login_WithValidUsernameAndPassword_ReturnsOkResult()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "testuser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _userManagerMock.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Nhập liệu viên" });

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Đăng nhập thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(user.UserName, response.Data.UserName);
        Assert.Equal(user.Email, response.Data.Email);
        Assert.Equal("Nhập liệu viên", response.Data.Role);
        Assert.NotEmpty(response.Data.Token);
    }

    [Fact]
    public async Task Login_WithValidEmailAndPassword_ReturnsOkResult()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "test@example.com",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _userManagerMock.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Kiểm định viên" });

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Đăng nhập thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal(user.Email, response.Data.Email);
        Assert.Equal("Kiểm định viên", response.Data.Role);
    }

    [Fact]
    public async Task Login_WithInvalidUsername_ReturnsUnauthorized()
    {
        // Arrange
        var request = new LoginRequestDto
        {
            UserNameOrEmail = "nonexistentuser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync((User?)null);
        _userManagerMock.Setup(x => x.FindByEmailAsync(request.UserNameOrEmail))
            .ReturnsAsync((User?)null);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Đăng nhập thất bại", response.Message);
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không chính xác", response.Errors);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "testuser",
            Password = "WrongPassword@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Failed);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Đăng nhập thất bại", response.Message);
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không chính xác", response.Errors);
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "inactiveuser",
            Email = "inactive@example.com",
            FullName = "Inactive User",
            IsActive = false
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "inactiveuser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Tài khoản bị vô hiệu hóa", response.Message);
        Assert.Contains("Tài khoản của bạn đã bị vô hiệu hóa", response.Errors[0]);
    }

    [Fact]
    public async Task Login_WithLockedOutUser_ReturnsUnauthorized()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "lockeduser",
            Email = "locked@example.com",
            FullName = "Locked User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "lockeduser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.LockedOut);

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Tài khoản bị khóa", response.Message);
        Assert.Contains("đăng nhập sai quá nhiều lần", response.Errors[0]);
    }

    [Theory]
    [InlineData("Nhập liệu viên")]
    [InlineData("Kiểm định viên")]
    [InlineData("Quản trị viên")]
    public async Task Login_WithDifferentRoles_ReturnsCorrectRole(string role)
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "testuser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _userManagerMock.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { role });

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(role, response.Data?.Role);
    }

    [Fact]
    public async Task Login_GeneratesValidJwtToken()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            UserName = "testuser",
            Email = "test@example.com",
            FullName = "Test User",
            IsActive = true
        };

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "testuser",
            Password = "Test@123"
        };

        _userManagerMock.Setup(x => x.FindByNameAsync(request.UserNameOrEmail))
            .ReturnsAsync(user);
        _signInManagerMock.Setup(x => x.CheckPasswordSignInAsync(user, request.Password, true))
            .ReturnsAsync(Microsoft.AspNetCore.Identity.SignInResult.Success);
        _userManagerMock.Setup(x => x.GetRolesAsync(user))
            .ReturnsAsync(new List<string> { "Nhập liệu viên" });

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.NotNull(response.Data);
        Assert.NotEmpty(response.Data.Token);
        
        // Validate JWT token structure
        var tokenHandler = new JwtSecurityTokenHandler();
        Assert.True(tokenHandler.CanReadToken(response.Data.Token));
        
        var jwtToken = tokenHandler.ReadJwtToken(response.Data.Token);
        
        // Verify token has claims
        Assert.NotEmpty(jwtToken.Claims);
        
        // Verify token metadata
        Assert.Equal("GHGEmissionsAPI", jwtToken.Issuer);
        Assert.Contains("GHGEmissionsClient", jwtToken.Audiences);
        
        // Verify token expiration (should be 60 minutes from now)
        var expectedExpiry = DateTime.UtcNow.AddMinutes(60);
        Assert.True(jwtToken.ValidTo > DateTime.UtcNow);
        Assert.True(jwtToken.ValidTo <= expectedExpiry.AddSeconds(5)); // Allow 5 seconds tolerance
        
        // Verify essential claims exist (using any claim type format)
        Assert.Contains(jwtToken.Claims, c => c.Value == user.Id.ToString());
        Assert.Contains(jwtToken.Claims, c => c.Value == user.UserName);
        Assert.Contains(jwtToken.Claims, c => c.Value == user.Email);
        Assert.Contains(jwtToken.Claims, c => c.Value == user.FullName);
        Assert.Contains(jwtToken.Claims, c => c.Value == "Nhập liệu viên");
    }

    #endregion
}
