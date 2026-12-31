using System.Security.Claims;
using TangyuanBackend.Dtos.Auth;

namespace TangyuanBackend.Services.Auth;

public interface ICapabilityService
{
    Task<CapabilitiesResponse> GetCapabilitiesAsync(
        ClaimsPrincipal user,
        CancellationToken cancellationToken = default);
}
