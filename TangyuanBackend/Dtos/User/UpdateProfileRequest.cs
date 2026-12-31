using System.ComponentModel.DataAnnotations;

namespace TangyuanBackend.Dtos.User;

public record UpdateProfileRequest
{
    [Required(ErrorMessage = "昵称不能为空。")]
    [StringLength(20, MinimumLength = 1, ErrorMessage = "昵称长度必须在 1 到 20 个字符之间。")]
    public required string Nickname { get; init; }

    public Guid? AvatarGuid { get; init; }

    [StringLength(32, ErrorMessage = "手机号长度不能超过 32 个字符。")]
    public string? PhoneNumber { get; init; }

    [StringLength(8, ErrorMessage = "地区代码长度不能超过 8 个字符。")]
    public string? IsoRegionName { get; init; }

    [StringLength(300, ErrorMessage = "个人简介长度不能超过 300 个字符。")]
    public string? Bio { get; init; }
}
