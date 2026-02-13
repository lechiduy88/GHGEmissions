using System.ComponentModel.DataAnnotations;

namespace GHGEmissions.Core.DTOs;

public class LoginRequestDto
{
    [Required(ErrorMessage = "Tên đăng nhập hoặc email là bắt buộc")]
    public string UserNameOrEmail { get; set; } = string.Empty;

    [Required(ErrorMessage = "Mật khẩu là bắt buộc")]
    public string Password { get; set; } = string.Empty;
}
