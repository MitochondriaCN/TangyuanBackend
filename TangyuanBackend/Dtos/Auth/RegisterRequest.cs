using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.Auth;

public record RegisterRequest
{
    [Required(ErrorMessage = "邮箱不能为空。")]
    [EmailAddress(ErrorMessage = "邮箱格式无效。")]
    public string Email { get; init; } = string.Empty;

    [Required(ErrorMessage = "密码不能为空。")]
    [MinLength(8, ErrorMessage = "密码长度至少为 8 位。")]
    [MaxLength(128, ErrorMessage = "密码长度不能超过 128 位。")]
    public string Password { get; init; } = string.Empty;

    [Required(ErrorMessage = "昵称不能为空。")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "昵称长度必须在 1 到 20 个字符之间。")]
    public string Nickname { get; init; } = string.Empty;

    public Guid? AvatarGuid { get; init; }

    [StringLength(32, ErrorMessage = "手机号长度不能超过 32 个字符。")]
    public string? PhoneNumber { get; init; }

    [StringLength(8, ErrorMessage = "地区代码长度不能超过 8 个字符。")]
    public string? IsoRegionName { get; init; }
}
