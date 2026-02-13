using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using GHGEmissions.Core.DTOs;
using GHGEmissions.Core.Entities;
using GHGEmissions.Core.Configuration;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController : ControllerBase
{
    private readonly UserManager<User> _userManager;
    private readonly SignInManager<User> _signInManager;
    private readonly RoleManager<IdentityRole<int>> _roleManager;
    private readonly ILogger<AuthController> _logger;
    private readonly JwtSettings _jwtSettings;

    public AuthController(
        UserManager<User> userManager,
        SignInManager<User> signInManager,
        RoleManager<IdentityRole<int>> roleManager,
        ILogger<AuthController> logger,
        IOptions<JwtSettings> jwtSettings)
    {
        _userManager = userManager;
        _signInManager = signInManager;
        _roleManager = roleManager;
        _logger = logger;
        _jwtSettings = jwtSettings.Value;
    }

    /// <summary>
    /// Register a new user (Admin only)
    /// </summary>
    /// <param name="request">Registration details</param>
    /// <returns>Registered user information</returns>
    [HttpPost("register")]
    // [Authorize(Roles = "Quản trị viên")] // Temporarily disabled for first user creation
    public async Task<ActionResult<ApiResponseDto<RegisterResponseDto>>> Register([FromBody] RegisterRequestDto request)
    {
        try
        {
            // Validate role exists
            if (!await _roleManager.RoleExistsAsync(request.Role))
            {
                return BadRequest(ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                    "Vai trò không hợp lệ",
                    new List<string> { $"Vai trò '{request.Role}' không tồn tại trong hệ thống" }
                ));
            }

            // Check if username already exists
            var existingUser = await _userManager.FindByNameAsync(request.UserName);
            if (existingUser != null)
            {
                return BadRequest(ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                    "Tên đăng nhập đã tồn tại",
                    new List<string> { $"Tên đăng nhập '{request.UserName}' đã được sử dụng" }
                ));
            }

            // Check if email already exists
            var existingEmail = await _userManager.FindByEmailAsync(request.Email);
            if (existingEmail != null)
            {
                return BadRequest(ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                    "Email đã tồn tại",
                    new List<string> { $"Email '{request.Email}' đã được sử dụng" }
                ));
            }

            // Create new user
            var user = new User
            {
                UserName = request.UserName,
                Email = request.Email,
                FullName = request.FullName,
                IsActive = true,
                CreatedAt = DateTime.UtcNow,
                UpdatedAt = DateTime.UtcNow
            };

            var result = await _userManager.CreateAsync(user, request.Password);

            if (!result.Succeeded)
            {
                var errors = result.Errors.Select(e => e.Description).ToList();
                return BadRequest(ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                    "Đăng ký thất bại",
                    errors
                ));
            }

            // Assign role to user
            var roleResult = await _userManager.AddToRoleAsync(user, request.Role);
            if (!roleResult.Succeeded)
            {
                // If role assignment fails, delete the user
                await _userManager.DeleteAsync(user);
                var errors = roleResult.Errors.Select(e => e.Description).ToList();
                return BadRequest(ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                    "Gán vai trò thất bại",
                    errors
                ));
            }

            _logger.LogInformation("User {UserName} registered successfully with role {Role}", user.UserName, request.Role);

            var response = new RegisterResponseDto
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email,
                FullName = user.FullName,
                Role = request.Role,
                IsActive = user.IsActive,
                CreatedAt = user.CreatedAt
            };

            return Ok(ApiResponseDto<RegisterResponseDto>.SuccessResponse(
                response,
                "Đăng ký người dùng thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while registering user {UserName}", request.UserName);
            return StatusCode(500, ApiResponseDto<RegisterResponseDto>.ErrorResponse(
                "Đã xảy ra lỗi khi đăng ký người dùng",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Login user with username/email and password
    /// </summary>
    /// <param name="request">Login credentials</param>
    /// <returns>User information and JWT token</returns>
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponseDto<LoginResponseDto>>> Login([FromBody] LoginRequestDto request)
    {
        try
        {
            _logger.LogInformation("Login attempt for user: {UserNameOrEmail}", request.UserNameOrEmail);
            
            // Find user by username or email
            User? user = await _userManager.FindByNameAsync(request.UserNameOrEmail);
            if (user == null)
            {
                user = await _userManager.FindByEmailAsync(request.UserNameOrEmail);
            }

            if (user == null)
            {
                _logger.LogWarning("User not found: {UserNameOrEmail}", request.UserNameOrEmail);
                return Unauthorized(ApiResponseDto<LoginResponseDto>.ErrorResponse(
                    "Đăng nhập thất bại",
                    new List<string> { "Tên đăng nhập hoặc mật khẩu không chính xác" }
                ));
            }

            // Check if user is active
            if (!user.IsActive)
            {
                return Unauthorized(ApiResponseDto<LoginResponseDto>.ErrorResponse(
                    "Tài khoản bị vô hiệu hóa",
                    new List<string> { "Tài khoản của bạn đã bị vô hiệu hóa. Vui lòng liên hệ quản trị viên." }
                ));
            }

            // Verify password
            var result = await _signInManager.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true);

            if (!result.Succeeded)
            {
                if (result.IsLockedOut)
                {
                    return Unauthorized(ApiResponseDto<LoginResponseDto>.ErrorResponse(
                        "Tài khoản bị khóa",
                        new List<string> { "Tài khoản của bạn đã bị khóa do đăng nhập sai quá nhiều lần. Vui lòng thử lại sau 15 phút." }
                    ));
                }

                return Unauthorized(ApiResponseDto<LoginResponseDto>.ErrorResponse(
                    "Đăng nhập thất bại",
                    new List<string> { "Tên đăng nhập hoặc mật khẩu không chính xác" }
                ));
            }

            // Get user roles
            var roles = await _userManager.GetRolesAsync(user);
            var role = roles.FirstOrDefault() ?? string.Empty;

            // Generate JWT token
            var token = GenerateJwtToken(user, role);

            _logger.LogInformation("User {UserName} logged in successfully", user.UserName);

            var response = new LoginResponseDto
            {
                UserId = user.Id,
                UserName = user.UserName,
                Email = user.Email ?? string.Empty,
                FullName = user.FullName,
                Role = role,
                IsActive = user.IsActive,
                Token = token
            };

            return Ok(ApiResponseDto<LoginResponseDto>.SuccessResponse(
                response,
                "Đăng nhập thành công"
            ));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error occurred while logging in user {UserNameOrEmail}", request.UserNameOrEmail);
            return StatusCode(500, ApiResponseDto<LoginResponseDto>.ErrorResponse(
                "Đã xảy ra lỗi khi đăng nhập",
                new List<string> { ex.Message }
            ));
        }
    }

    /// <summary>
    /// Generate JWT token for authenticated user
    /// </summary>
    /// <param name="user">The authenticated user</param>
    /// <param name="role">The user's role</param>
    /// <returns>JWT token string</returns>
    private string GenerateJwtToken(User user, string role)
    {
        // Create claims for the token
        var claims = new List<Claim>
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new Claim(ClaimTypes.Name, user.UserName ?? string.Empty),
            new Claim(ClaimTypes.Email, user.Email ?? string.Empty),
            new Claim(ClaimTypes.GivenName, user.FullName),
            new Claim(ClaimTypes.Role, role),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(JwtRegisteredClaimNames.Iat, DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64)
        };

        // Create signing key
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtSettings.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Create token descriptor
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(_jwtSettings.ExpiryInMinutes),
            Issuer = _jwtSettings.Issuer,
            Audience = _jwtSettings.Audience,
            SigningCredentials = credentials
        };

        // Generate token
        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}

