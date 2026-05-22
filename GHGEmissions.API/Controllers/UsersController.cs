using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using GHGEmissions.Infrastructure.Services;
using GHGEmissions.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;
using GHGEmissions.Core.DTOs;
using UserDto = GHGEmissions.Infrastructure.Services.UserDto;

namespace GHGEmissions.API.Controllers;

[ApiController]
[Route("api/[controller]")]
// Temporarily remove role check to debug
// [Authorize(Roles = "Admin")]
[Authorize]
public class UsersController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    private readonly UserManagementService _userManagementService;
    private readonly ILogger<UsersController> _logger;

    public UsersController(
        ApplicationDbContext context,
        UserManagementService userManagementService,
        ILogger<UsersController> logger)
    {
        _context = context;
        _userManagementService = userManagementService;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<ApiResponseDto<IEnumerable<UserDto>>>> GetUsers()
    {
        try
        {
            var users = await _context.Users
                .Include(u => u.Role)
                .Select(u => new UserDto
                {
                    UserId = u.Id,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email,
                    FullName = u.FullName,
                    IsActive = u.IsActive,
                    Role = u.Role != null ? u.Role.Name ?? "User" : "User",
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = null
                })
                .OrderBy(u => u.UserName)
                .ToListAsync();

            return Ok(ApiResponseDto<IEnumerable<UserDto>>.SuccessResponse(users));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching users");
            return StatusCode(500, ApiResponseDto<IEnumerable<UserDto>>.ErrorResponse("Lỗi khi lấy danh sách người dùng"));
        }
    }

    [HttpGet("{id}")]
    public async Task<ActionResult<ApiResponseDto<UserDto>>> GetUser(int id)
    {
        try
        {
            var user = await _context.Users
                .Include(u => u.Role)
                .Where(u => u.Id == id)
                .Select(u => new UserDto
                {
                    UserId = u.Id,
                    UserName = u.UserName ?? string.Empty,
                    Email = u.Email,
                    FullName = u.FullName,
                    IsActive = u.IsActive,
                    Role = u.Role != null ? u.Role.Name ?? "User" : "User",
                    CreatedAt = u.CreatedAt,
                    LastLoginAt = null
                })
                .FirstOrDefaultAsync();

            if (user == null)
            {
                return NotFound(ApiResponseDto<UserDto>.ErrorResponse("Không tìm thấy người dùng"));
            }

            return Ok(ApiResponseDto<UserDto>.SuccessResponse(user));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching user {UserId}", id);
            return StatusCode(500, ApiResponseDto<UserDto>.ErrorResponse("Lỗi khi lấy thông tin người dùng"));
        }
    }

    [HttpPost]
    public async Task<ActionResult<ApiResponseDto<UserDto>>> CreateUser([FromBody] CreateUserRequest request)
    {
        try
        {
            var result = await _userManagementService.CreateUserAsync(request);
            
            if (!result.Success)
            {
                return BadRequest(ApiResponseDto<UserDto>.ErrorResponse(result.Message));
            }

            return CreatedAtAction(nameof(GetUser), new { id = result.User!.UserId }, ApiResponseDto<UserDto>.SuccessResponse(result.User!));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error creating user");
            return StatusCode(500, ApiResponseDto<UserDto>.ErrorResponse("Lỗi khi tạo người dùng"));
        }
    }

    [HttpPut("{id}")]
    public async Task<ActionResult<ApiResponseDto<UserDto>>> UpdateUser(int id, [FromBody] UpdateUserRequest request)
    {
        try
        {
            var result = await _userManagementService.UpdateUserAsync(id, request);
            
            if (!result.Success)
            {
                if (result.Message.Contains("không tìm thấy"))
                {
                    return NotFound(ApiResponseDto<UserDto>.ErrorResponse(result.Message));
                }
                return BadRequest(ApiResponseDto<UserDto>.ErrorResponse(result.Message));
            }

            return Ok(ApiResponseDto<UserDto>.SuccessResponse(result.User!));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating user {UserId}", id);
            return StatusCode(500, ApiResponseDto<UserDto>.ErrorResponse("Lỗi khi cập nhật người dùng"));
        }
    }

    [HttpPut("{id}/change-password")]
    public async Task<ActionResult<ApiResponseDto<object>>> ChangePassword(int id, [FromBody] ChangePasswordRequest request)
    {
        try
        {
            var result = await _userManagementService.ChangePasswordAsync(id, request);
            
            if (!result.Success)
            {
                if (result.Message.Contains("không tìm thấy"))
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse(result.Message));
                }
                return BadRequest(ApiResponseDto<object>.ErrorResponse(result.Message));
            }

            return Ok(ApiResponseDto<object>.SuccessResponse(new { message = result.Message }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error changing password for user {UserId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi đổi mật khẩu"));
        }
    }

    [HttpPut("{id}/toggle-status")]
    public async Task<ActionResult<ApiResponseDto<object>>> ToggleUserStatus(int id)
    {
        try
        {
            var result = await _userManagementService.ToggleUserStatusAsync(id);
            
            if (!result.Success)
            {
                return NotFound(ApiResponseDto<object>.ErrorResponse(result.Message));
            }

            return Ok(ApiResponseDto<object>.SuccessResponse(new { message = result.Message, isActive = result.IsActive }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error toggling status for user {UserId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi thay đổi trạng thái người dùng"));
        }
    }

    [HttpDelete("{id}")]
    public async Task<ActionResult<ApiResponseDto<object>>> DeleteUser(int id)
    {
        try
        {
            var result = await _userManagementService.DeleteUserAsync(id);
            
            if (!result.Success)
            {
                if (result.Message.Contains("không tìm thấy"))
                {
                    return NotFound(ApiResponseDto<object>.ErrorResponse(result.Message));
                }
                return BadRequest(ApiResponseDto<object>.ErrorResponse(result.Message));
            }

            return Ok(ApiResponseDto<object>.SuccessResponse(new { message = result.Message }));
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting user {UserId}", id);
            return StatusCode(500, ApiResponseDto<object>.ErrorResponse("Lỗi khi xóa người dùng"));
        }
    }
}
