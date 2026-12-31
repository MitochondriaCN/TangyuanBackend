namespace TangyuanBackend.Services.User;

public enum ChangePasswordStatus
{
    Success,
    UserNotFound,
    InvalidCurrentPassword
}

public record ChangePasswordResult(ChangePasswordStatus Status);
