using System.Security.Claims;
using TangyuanBackend.Models;

namespace TangyuanBackend.Authorization;

public class HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public long? UserId => Principal?.GetUserId();

    public UserRole? Role =>
        Enum.TryParse<UserRole>(Principal?.FindFirstValue("role"), ignoreCase: true, out var role)
            ? role
            : null;
}
