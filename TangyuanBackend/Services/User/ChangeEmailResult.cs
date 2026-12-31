using TangyuanBackend.Dtos.Auth;

namespace TangyuanBackend.Services.User;

public enum ChangeEmailStatus
{
    Success,
    UserNotFound,
    InvalidCurrentPassword,
    InvalidEmail,
    EmailAlreadyExists
}

public record ChangeEmailResult(ChangeEmailStatus Status, UserProfileDto? Response = null);
