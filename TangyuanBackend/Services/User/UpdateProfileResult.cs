using TangyuanBackend.Dtos.Auth;

namespace TangyuanBackend.Services.User;

public enum UpdateProfileStatus
{
    Success,
    UserNotFound,
    InvalidProfile
}

public record UpdateProfileResult(UpdateProfileStatus Status, UserProfileDto? Response = null);
