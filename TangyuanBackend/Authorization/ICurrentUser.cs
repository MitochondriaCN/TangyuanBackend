using TangyuanBackend.Models;

namespace TangyuanBackend.Authorization;

public interface ICurrentUser
{
    long? UserId { get; }

    UserRole? Role { get; }

    bool IsModeratorOrAdmin => Role is UserRole.Moderator or UserRole.Admin;

    bool IsAdmin => Role is UserRole.Admin;
}
