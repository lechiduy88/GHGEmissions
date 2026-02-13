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

namespace GHGEmissions.Tests.IntegrationTests;

public class AuthControllerIntegrationTests : IDisposable
{
    private readonly ServiceProvider _serviceProvider;
    private readonly ApplicationDbContext _context;
    private readonly AuthController _controller;

    public AuthControllerIntegrationTests()
    {
        var services = new ServiceCollection();

        // Configure in-memory database for testing
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseInMemoryDatabase($"TestAuthDb_{Guid.NewGuid()}"));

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

        // Seed roles for testing
        SeedRolesAsync().Wait();

        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var signInManager = _serviceProvider.GetRequiredService<SignInManager<User>>();
        var roleManager = _serviceProvider.GetRequiredService<RoleManager<IdentityRole<int>>>();
        var logger = _serviceProvider.GetRequiredService<ILogger<AuthController>>();
        var jwtSettings = _serviceProvider.GetRequiredService<IOptions<JwtSettings>>();

        _controller = new AuthController(userManager, signInManager, roleManager, logger, jwtSettings);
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

    [Fact]
    public async Task Register_WithValidData_CreatesUserInDatabase()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "integrationuser",
            Email = "integration@example.com",
            Password = "Test@123",
            FullName = "Integration Test User",
            Role = "Nhập liệu viên"
        };

        // Act
        var result = await _controller.Register(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(okResult.Value);
        Assert.True(response.Success);

        // Verify user exists in database
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == request.UserName);
        Assert.NotNull(user);
        Assert.Equal(request.Email, user.Email);
        Assert.Equal(request.FullName, user.FullName);
        Assert.True(user.IsActive);

        // Verify role assignment
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var roles = await userManager.GetRolesAsync(user);
        Assert.Contains(request.Role, roles);
    }

    [Fact]
    public async Task Register_WithDuplicateUsername_DoesNotCreateUser()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var existingUser = new User
        {
            UserName = "duplicateuser",
            Email = "first@example.com",
            FullName = "First User",
            IsActive = true
        };
        await userManager.CreateAsync(existingUser, "Test@123");

        var request = new RegisterRequestDto
        {
            UserName = "duplicateuser",
            Email = "second@example.com",
            Password = "Test@123",
            FullName = "Second User",
            Role = "Nhập liệu viên"
        };

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);

        // Verify only one user exists
        var userCount = await _context.Users.CountAsync(u => u.UserName == "duplicateuser");
        Assert.Equal(1, userCount);
    }

    [Fact]
    public async Task Register_WithDuplicateEmail_DoesNotCreateUser()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var existingUser = new User
        {
            UserName = "firstuser",
            Email = "duplicate@example.com",
            FullName = "First User",
            IsActive = true
        };
        await userManager.CreateAsync(existingUser, "Test@123");

        var request = new RegisterRequestDto
        {
            UserName = "seconduser",
            Email = "duplicate@example.com",
            Password = "Test@123",
            FullName = "Second User",
            Role = "Nhập liệu viên"
        };

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);

        // Verify only one user with this email exists
        var userCount = await _context.Users.CountAsync(u => u.Email == "duplicate@example.com");
        Assert.Equal(1, userCount);
    }

    [Theory]
    [InlineData("Nhập liệu viên", "nhaplieuvien")]
    [InlineData("Kiểm định viên", "kiemdinhvien")]
    [InlineData("Quản trị viên", "quantrivien")]
    public async Task Register_WithAllValidRoles_AssignsRoleCorrectly(string role, string usernamePrefix)
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = $"{usernamePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}",
            Email = $"{usernamePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}@example.com",
            Password = "Test@123",
            FullName = $"User with {role} role",
            Role = role
        };

        // Act
        var result = await _controller.Register(request);

        // Assert - Debug output if BadRequest
        if (result.Result is BadRequestObjectResult badRequest)
        {
            var errorResponse = badRequest.Value as ApiResponseDto<RegisterResponseDto>;
            var errorMessage = $"Registration failed: {errorResponse?.Message}. Errors: {string.Join(", ", errorResponse?.Errors ?? new List<string>())}";
            Assert.Fail(errorMessage);
        }

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(okResult.Value);
        Assert.True(response.Success);

        // Verify role assignment
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = await userManager.FindByNameAsync(request.UserName);
        Assert.NotNull(user);
        var userRoles = await userManager.GetRolesAsync(user);
        Assert.Contains(role, userRoles);
    }

    [Fact]
    public async Task Register_WithInvalidPassword_DoesNotCreateUser()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "weakpassuser",
            Email = "weak@example.com",
            Password = "weak",
            FullName = "Weak Password User",
            Role = "Nhập liệu viên"
        };

        var initialUserCount = await _context.Users.CountAsync();

        // Act
        var result = await _controller.Register(request);

        // Assert
        var badRequestResult = Assert.IsType<BadRequestObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<RegisterResponseDto>>(badRequestResult.Value);
        Assert.False(response.Success);

        // Verify no new user was created
        var finalUserCount = await _context.Users.CountAsync();
        Assert.Equal(initialUserCount, finalUserCount);
    }

    [Fact]
    public async Task Register_SetsCorrectTimestamps()
    {
        // Arrange
        var beforeRegistration = DateTime.UtcNow;
        var request = new RegisterRequestDto
        {
            UserName = "timestampuser",
            Email = "timestamp@example.com",
            Password = "Test@123",
            FullName = "Timestamp User",
            Role = "Nhập liệu viên"
        };

        // Act
        await _controller.Register(request);
        var afterRegistration = DateTime.UtcNow;

        // Assert
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == request.UserName);
        Assert.NotNull(user);
        Assert.InRange(user.CreatedAt, beforeRegistration, afterRegistration);
        Assert.InRange(user.UpdatedAt, beforeRegistration, afterRegistration);
    }

    [Fact]
    public async Task Register_SetsUserAsActiveByDefault()
    {
        // Arrange
        var request = new RegisterRequestDto
        {
            UserName = "activeuser",
            Email = "active@example.com",
            Password = "Test@123",
            FullName = "Active User",
            Role = "Nhập liệu viên"
        };

        // Act
        await _controller.Register(request);

        // Assert
        var user = await _context.Users.FirstOrDefaultAsync(u => u.UserName == request.UserName);
        Assert.NotNull(user);
        Assert.True(user.IsActive);
    }

    #region Login Integration Tests

    [Fact]
    public async Task Login_WithValidUsername_ReturnsSuccessAndToken()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "loginuser",
            Email = "login@example.com",
            FullName = "Login User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Nhập liệu viên");

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "loginuser",
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("Đăng nhập thành công", response.Message);
        Assert.NotNull(response.Data);
        Assert.Equal("loginuser", response.Data.UserName);
        Assert.Equal("login@example.com", response.Data.Email);
        Assert.Equal("Nhập liệu viên", response.Data.Role);
        Assert.NotEmpty(response.Data.Token);
    }

    [Fact]
    public async Task Login_WithValidEmail_ReturnsSuccessAndToken()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "emailloginuser",
            Email = "emaillogin@example.com",
            FullName = "Email Login User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Kiểm định viên");

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "emaillogin@example.com",
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal("emailloginuser", response.Data?.UserName);
        Assert.Equal("Kiểm định viên", response.Data?.Role);
    }

    [Fact]
    public async Task Login_WithInvalidPassword_ReturnsUnauthorized()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "wrongpassuser",
            Email = "wrongpass@example.com",
            FullName = "Wrong Pass User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "wrongpassuser",
            Password = "WrongPassword@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Đăng nhập thất bại", response.Message);
    }

    [Fact]
    public async Task Login_WithNonExistentUser_ReturnsUnauthorized()
    {
        // Arrange
        var request = new LoginRequestDto
        {
            UserNameOrEmail = "nonexistentuser",
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Contains("Tên đăng nhập hoặc mật khẩu không chính xác", response.Errors);
    }

    [Fact]
    public async Task Login_WithInactiveUser_ReturnsUnauthorized()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "inactiveloginuser",
            Email = "inactivelogin@example.com",
            FullName = "Inactive Login User",
            IsActive = false
        };
        await userManager.CreateAsync(user, "Test@123");

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "inactiveloginuser",
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Tài khoản bị vô hiệu hóa", response.Message);
    }

    [Fact]
    public async Task Login_AfterMultipleFailedAttempts_LocksOutUser()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "lockoutuser",
            Email = "lockout@example.com",
            FullName = "Lockout User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");

        var wrongRequest = new LoginRequestDto
        {
            UserNameOrEmail = "lockoutuser",
            Password = "WrongPassword@123"
        };

        // Act - Attempt login 5 times with wrong password
        for (int i = 0; i < 5; i++)
        {
            await _controller.Login(wrongRequest);
        }

        // Try with correct password after lockout
        var correctRequest = new LoginRequestDto
        {
            UserNameOrEmail = "lockoutuser",
            Password = "Test@123"
        };
        var result = await _controller.Login(correctRequest);

        // Assert
        var unauthorizedResult = Assert.IsType<UnauthorizedObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(unauthorizedResult.Value);
        Assert.False(response.Success);
        Assert.Equal("Tài khoản bị khóa", response.Message);
    }

    [Theory]
    [InlineData("Nhập liệu viên", "dataentry")]
    [InlineData("Kiểm định viên", "verifier")]
    [InlineData("Quản trị viên", "admin")]
    public async Task Login_WithDifferentRoles_ReturnsCorrectRoleInToken(string role, string rolePrefix)
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var username = $"roleuser_{rolePrefix}_{Guid.NewGuid().ToString("N").Substring(0, 8)}";
        var user = new User
        {
            UserName = username,
            Email = $"{username}@example.com",
            FullName = $"User with {role}",
            IsActive = true
        };
        var createResult = await userManager.CreateAsync(user, "Test@123");
        
        // Debug: Check if user creation succeeded
        if (!createResult.Succeeded)
        {
            var errors = string.Join(", ", createResult.Errors.Select(e => e.Description));
            Assert.Fail($"User creation failed: {errors}");
        }
        
        var roleResult = await userManager.AddToRoleAsync(user, role);
        
        // Debug: Check if role assignment succeeded
        if (!roleResult.Succeeded)
        {
            var errors = string.Join(", ", roleResult.Errors.Select(e => e.Description));
            Assert.Fail($"Role assignment failed: {errors}");
        }

        var request = new LoginRequestDto
        {
            UserNameOrEmail = username,
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert - Debug output if not OK
        if (result.Result is UnauthorizedObjectResult unauthorizedResult)
        {
            var errorResponse = unauthorizedResult.Value as ApiResponseDto<LoginResponseDto>;
            var errorMessage = $"Login failed: {errorResponse?.Message}. Errors: {string.Join(", ", errorResponse?.Errors ?? new List<string>())}";
            Assert.Fail(errorMessage);
        }

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.True(response.Success);
        Assert.Equal(role, response.Data?.Role);
    }

    [Fact]
    public async Task Login_ReturnsUserInformation()
    {
        // Arrange
        var userManager = _serviceProvider.GetRequiredService<UserManager<User>>();
        var user = new User
        {
            UserName = "infouser",
            Email = "info@example.com",
            FullName = "Information User",
            IsActive = true
        };
        await userManager.CreateAsync(user, "Test@123");
        await userManager.AddToRoleAsync(user, "Nhập liệu viên");

        var request = new LoginRequestDto
        {
            UserNameOrEmail = "infouser",
            Password = "Test@123"
        };

        // Act
        var result = await _controller.Login(request);

        // Assert
        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<ApiResponseDto<LoginResponseDto>>(okResult.Value);
        Assert.NotNull(response.Data);
        Assert.Equal("infouser", response.Data.UserName);
        Assert.Equal("info@example.com", response.Data.Email);
        Assert.Equal("Information User", response.Data.FullName);
        Assert.True(response.Data.IsActive);
        Assert.True(response.Data.UserId > 0);
    }

    #endregion

    public void Dispose()
    {
        _context.Database.EnsureDeleted();
        _context.Dispose();
        _serviceProvider.Dispose();
    }
}
