namespace TangyuanBackend.Dtos.User;

public record PublicUserDto(
    long Id,
    string Nickname,
    Guid? AvatarGuid,
    string? IsoRegionName,
    string? Bio,
    DateTimeOffset CreatedAt);
