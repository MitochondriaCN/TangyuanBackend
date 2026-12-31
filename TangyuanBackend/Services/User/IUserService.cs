using TangyuanBackend.Dtos.Auth;
using TangyuanBackend.Dtos.User;

namespace TangyuanBackend.Services.User;

public interface IUserService
{
    Task<PublicUserDto?> GetPublicByIdAsync(long userId, CancellationToken cancellationToken = default);

    Task<UserProfileDto?> GetProfileAsync(long userId, CancellationToken cancellationToken = default);

    Task<UpdateProfileResult> UpdateProfileAsync(
        long userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangeEmailResult> ChangeEmailAsync(
        long userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken = default);

    Task<ChangePasswordResult> ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default);

    Task<DeleteUserResult> DeleteAsync(long userId, CancellationToken cancellationToken = default);
}
