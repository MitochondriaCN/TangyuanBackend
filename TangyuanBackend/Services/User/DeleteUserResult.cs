namespace TangyuanBackend.Services.User;

public enum DeleteUserStatus
{
    Success,
    UserNotFound
}

public record DeleteUserResult(DeleteUserStatus Status);
