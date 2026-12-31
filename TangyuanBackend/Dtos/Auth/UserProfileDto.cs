namespace TangyuanBackend.Dtos.Auth;

public record UserProfileDto(
    long Id,
    string Email,
    string Nickname,
    string Role,
    Guid? AvatarGuid,
    string? PhoneNumber,
    string? IsoRegionName,
    string? Bio,
    DateTimeOffset CreatedAt);
