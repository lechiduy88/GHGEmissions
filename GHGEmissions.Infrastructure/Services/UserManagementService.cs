using GHGEmissions.Infrastructure.Data;
using GHGEmissions.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Security.Cryptography;
using System.Text;

namespace GHGEmissions.Infrastructure.Services;

public class UserManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<UserManagementService> _logger;
    private readonly IPasswordHasherService _passwordHasher;

    public UserManagementService(
        ApplicationDbContext context,
        ILogger<UserManagementService> logger,
        IPasswordHasherService passwordHasher)
    {
        _context = context;
        _logger = logger;
        _passwordHasher = passwordHasher;
    }

    public async Task<UserOperationResult> CreateUserAsync(CreateUserRequest request)
    {
        // Validate username
        if (string.IsNullOrWhiteSpace(request.UserName))
        {
            return UserOperationResult.Failure("Tên đăng nhập không được để trống");
        }

        if (request.UserName.Length < 3)
        {
            return UserOperationResult.Failure("Tên đăng nhập phải có ít nhất 3 ký tự");
        }

        // Check if username already exists
        var existingUser = await _context.Users
            .FirstOrDefaultAsync(u => u.UserName == request.UserName);

        if (existingUser != null)
        {
            return UserOperationResult.Failure("Tên đăng nhập đã tồn tại");
        }

        // Validate password
        if (string.IsNullOrWhiteSpace(request.Password))
        {
            return UserOperationResult.Failure("Mật khẩu không được để trống");
        }

        if (request.Password.Length < 6)
        {
            return UserOperationResult.Failure("Mật khẩu phải có ít nhất 6 ký tự");
        }

        // Validate role
        var validRoles = new[] { "Admin", "Người nhập liệu" };
        if (!validRoles.Contains(request.Role))
        {
            return UserOperationResult.Failure("Vai trò không hợp lệ");
        }

        // Get role from database
        var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == request.Role);
        if (role == null)
        {
            return UserOperationResult.Failure("Vai trò không tồn tại trong hệ thống");
        }

        // Create user
        var user = new User
        {
            UserName = request.UserName,
            Email = request.Email,
            FullName = request.FullName ?? request.UserName,
            PasswordHash = _passwordHasher.HashPassword(request.Password),
            RoleId = role.Id,
            IsActive = true,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Users.Add(user);
        await _context.SaveChangesAsync();

        _logger.LogInformation("User created: {UserName} with role {Role}", user.UserName, request.Role);

        var userDto = new UserDto
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            FullName = user.FullName,
            IsActive = user.IsActive,
            Role = request.Role,
            CreatedAt = user.CreatedAt,
            LastLoginAt = null
        };

        return UserOperationResult.SuccessResult("Tạo người dùng thành công", userDto);
    }

    public async Task<UserOperationResult> UpdateUserAsync(int userId, UpdateUserRequest request)
    {
        var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return UserOperationResult.Failure("Không tìm thấy người dùng");
        }

        // Update fields if provided
        if (!string.IsNullOrWhiteSpace(request.Email))
        {
            user.Email = request.Email;
        }

        if (!string.IsNullOrWhiteSpace(request.FullName))
        {
            user.FullName = request.FullName;
        }

        if (!string.IsNullOrWhiteSpace(request.Role))
        {
            var validRoles = new[] { "Admin", "Người nhập liệu" };
            if (!validRoles.Contains(request.Role))
            {
                return UserOperationResult.Failure("Vai trò không hợp lệ");
            }
            
            var role = await _context.Roles.FirstOrDefaultAsync(r => r.Name == request.Role);
            if (role == null)
            {
                return UserOperationResult.Failure("Vai trò không tồn tại trong hệ thống");
            }
            user.RoleId = role.Id;
        }

        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("User updated: {UserName}", user.UserName);

        var userDto = new UserDto
        {
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email,
            FullName = user.FullName,
            IsActive = user.IsActive,
            Role = user.Role?.Name ?? "User",
            CreatedAt = user.CreatedAt,
            LastLoginAt = null
        };

        return UserOperationResult.SuccessResult("Cập nhật người dùng thành công", userDto);
    }

    public async Task<UserOperationResult> ChangePasswordAsync(int userId, ChangePasswordRequest request)
    {
        var user = await _context.Users.FindAsync(userId);

        if (user == null)
        {
            return UserOperationResult.Failure("Không tìm thấy người dùng");
        }

        if (string.IsNullOrWhiteSpace(request.NewPassword))
        {
            return UserOperationResult.Failure("Mật khẩu mới không được để trống");
        }

        if (request.NewPassword.Length < 6)
        {
            return UserOperationResult.Failure("Mật khẩu phải có ít nhất 6 ký tự");
        }

        user.PasswordHash = _passwordHasher.HashPassword(request.NewPassword);
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        _logger.LogInformation("Password changed for user: {UserName}", user.UserName);

        return UserOperationResult.SuccessResult("Đổi mật khẩu thành công");
    }

    public async Task<UserStatusResult> ToggleUserStatusAsync(int userId)
    {
        var user = await _context.Users.FindAsync(userId);

        if (user == null)
        {
            return UserStatusResult.FailureResult("Không tìm thấy người dùng");
        }

        user.IsActive = !user.IsActive;
        user.UpdatedAt = DateTime.UtcNow;
        await _context.SaveChangesAsync();

        var status = user.IsActive ? "kích hoạt" : "vô hiệu hóa";
        _logger.LogInformation("User {UserName} status changed to: {Status}", user.UserName, status);

        return UserStatusResult.SuccessResult($"Đã {status} người dùng thành công", user.IsActive);
    }

    public async Task<UserOperationResult> DeleteUserAsync(int userId)
    {
        var user = await _context.Users.Include(u => u.Role).FirstOrDefaultAsync(u => u.Id == userId);

        if (user == null)
        {
            return UserOperationResult.Failure("Không tìm thấy người dùng");
        }

        // Prevent deleting the last admin
        if (user.Role?.Name == "Admin")
        {
            var adminRoleId = user.RoleId;
            var adminCount = await _context.Users.CountAsync(u => u.RoleId == adminRoleId);
            if (adminCount <= 1)
            {
                return UserOperationResult.Failure("Không thể xóa admin cuối cùng trong hệ thống");
            }
        }

        _context.Users.Remove(user);
        await _context.SaveChangesAsync();

        _logger.LogInformation("User deleted: {UserName}", user.UserName);

        return UserOperationResult.SuccessResult("Xóa người dùng thành công");
    }
}

// Result classes
public class UserOperationResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public UserDto? User { get; set; }

    public static UserOperationResult SuccessResult(string message, UserDto? user = null)
    {
        return new UserOperationResult { Success = true, Message = message, User = user };
    }

    public static UserOperationResult Failure(string message)
    {
        return new UserOperationResult { Success = false, Message = message };
    }
}

public class UserStatusResult
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public bool IsActive { get; set; }

    public static UserStatusResult SuccessResult(string message, bool isActive)
    {
        return new UserStatusResult { Success = true, Message = message, IsActive = isActive };
    }

    public static UserStatusResult FailureResult(string message)
    {
        return new UserStatusResult { Success = false, Message = message };
    }
}

// DTOs (matching controller)
public class UserDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public bool IsActive { get; set; }
    public string Role { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class CreateUserRequest
{
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string Role { get; set; } = "User";
}

public class UpdateUserRequest
{
    public string? Email { get; set; }
    public string? FullName { get; set; }
    public string? Role { get; set; }
}

public class ChangePasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}
