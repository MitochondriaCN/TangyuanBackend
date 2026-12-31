namespace TangyuanBackend.Services.Post;

public enum DeletePostStatus
{
    Success,
    NotFound,
    Forbidden
}

public record DeletePostResult(DeletePostStatus Status);
