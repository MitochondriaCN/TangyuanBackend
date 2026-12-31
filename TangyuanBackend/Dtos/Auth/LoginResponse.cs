namespace TangyuanBackend.Dtos.Auth;

public record LoginResponse(
    string AccessToken,
    DateTimeOffset ExpiresAt,
    UserProfileDto User);
