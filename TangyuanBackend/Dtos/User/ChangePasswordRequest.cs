using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.User;

public record ChangePasswordRequest
{
    [Required(ErrorMessage = "当前密码不能为空。")]
    public required string CurrentPassword { get; init; }

    [Required(ErrorMessage = "新密码不能为空。")]
    [MinLength(8, ErrorMessage = "新密码长度至少为 8 位。")]
    [MaxLength(128, ErrorMessage = "新密码长度不能超过 128 位。")]
    public required string NewPassword { get; init; }
}
