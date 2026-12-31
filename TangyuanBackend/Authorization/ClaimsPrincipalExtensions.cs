using System.Security.Claims;

namespace TangyuanBackend.Authorization;

public static class ClaimsPrincipalExtensions
{
    public static long? GetUserId(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return long.TryParse(subject, out var userId) && userId > 0 ? userId : null;
    }
}
