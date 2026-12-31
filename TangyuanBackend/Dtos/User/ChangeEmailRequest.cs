using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.User;

public record ChangeEmailRequest
{
    [Required(ErrorMessage = "新邮箱不能为空。")]
    [EmailAddress(ErrorMessage = "邮箱格式无效。")]
    public required string Email { get; init; }

    [Required(ErrorMessage = "当前密码不能为空。")]
    public required string CurrentPassword { get; init; }
}
