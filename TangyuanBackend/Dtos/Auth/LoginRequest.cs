using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Auth;

public record LoginRequest
{
    [Required(ErrorMessage = "邮箱或手机号不能为空。")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "密码不能为空。")]
    public string Password { get; init; } = string.Empty;
}
