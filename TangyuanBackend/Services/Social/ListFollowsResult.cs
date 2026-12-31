using TangyuanBackend.Dtos.Common;
using TangyuanBackend.Dtos.User;

namespace TangyuanBackend.Services.Social;

public enum ListFollowsStatus
{
    Success,
    UserNotFound
}

public record ListFollowsResult(ListFollowsStatus Status, PagedResponse<PublicUserDto>? Response = null);
