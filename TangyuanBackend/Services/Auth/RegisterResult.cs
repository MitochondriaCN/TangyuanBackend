using TangyuanBackend.Dtos.Auth;

namespace TangyuanBackend.Services.Auth;

public enum RegisterStatus
{
    Success,
    EmailAlreadyExists,
    InvalidProfile
}

public record RegisterResult(RegisterStatus Status, LoginResponse? Response = null);
