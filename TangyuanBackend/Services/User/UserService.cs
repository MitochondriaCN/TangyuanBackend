using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Dtos.Auth;
using TangyuanBackend.Dtos.User;
using TangyuanBackend.Infra;
using TangyuanBackend.Models.ValueObjects;

namespace TangyuanBackend.Services.User;

public class UserService(
    AppDbContext db,
    IPasswordHasher<Models.User> passwordHasher) : IUserService
{
    public Task<PublicUserDto?> GetPublicByIdAsync(long userId, CancellationToken cancellationToken = default) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new PublicUserDto(
                u.Id,
                u.Nickname.Value,
                u.AvatarGuid,
                u.IsoRegionName,
                u.Bio,
                u.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);

    public Task<UserProfileDto?> GetProfileAsync(long userId, CancellationToken cancellationToken = default) =>
        db.Users.AsNoTracking()
            .Where(u => u.Id == userId)
            .Select(u => new UserProfileDto(
                u.Id,
                u.MailAddress.Value,
                u.Nickname.Value,
                u.Role.ToString(),
                u.AvatarGuid,
                u.PhoneNumber,
                u.IsoRegionName,
                u.Bio,
                u.CreatedAt))
            .SingleOrDefaultAsync(cancellationToken);

    public async Task<UpdateProfileResult> UpdateProfileAsync(
        long userId,
        UpdateProfileRequest request,
        CancellationToken cancellationToken = default)
    {
        Nickname nickname;
        try
        {
            nickname = new Nickname(request.Nickname);
        }
        catch (ArgumentException)
        {
            return new UpdateProfileResult(UpdateProfileStatus.InvalidProfile);
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return new UpdateProfileResult(UpdateProfileStatus.UserNotFound);

        user.Nickname = nickname;
        user.AvatarGuid = request.AvatarGuid;
        user.PhoneNumber = NormalizeOptional(request.PhoneNumber);
        user.IsoRegionName = NormalizeRegion(request.IsoRegionName);
        user.Bio = NormalizeOptional(request.Bio);
        user.UpdatedAt = DateTimeOffset.UtcNow;

        await db.SaveChangesAsync(cancellationToken);

        return new UpdateProfileResult(
            UpdateProfileStatus.Success,
            new UserProfileDto(
                user.Id,
                user.MailAddress.Value,
                user.Nickname.Value,
                user.Role.ToString(),
                user.AvatarGuid,
                user.PhoneNumber,
                user.IsoRegionName,
                user.Bio,
                user.CreatedAt));
    }

    public async Task<ChangeEmailResult> ChangeEmailAsync(
        long userId,
        ChangeEmailRequest request,
        CancellationToken cancellationToken = default)
    {
        MailAddress mailAddress;
        try
        {
            mailAddress = new MailAddress(request.Email);
        }
        catch (ArgumentException)
        {
            return new ChangeEmailResult(ChangeEmailStatus.InvalidEmail);
        }

        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return new ChangeEmailResult(ChangeEmailStatus.UserNotFound);

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
            return new ChangeEmailResult(ChangeEmailStatus.InvalidCurrentPassword);

        if (await db.Users.AnyAsync(u => u.Id != userId && u.MailAddress.Value == mailAddress.Value, cancellationToken))
            return new ChangeEmailResult(ChangeEmailStatus.EmailAlreadyExists);

        user.MailAddress = mailAddress;
        user.UpdatedAt = DateTimeOffset.UtcNow;

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new ChangeEmailResult(ChangeEmailStatus.EmailAlreadyExists);
        }

        return new ChangeEmailResult(
            ChangeEmailStatus.Success,
            new UserProfileDto(
                user.Id,
                user.MailAddress.Value,
                user.Nickname.Value,
                user.Role.ToString(),
                user.AvatarGuid,
                user.PhoneNumber,
                user.IsoRegionName,
                user.Bio,
                user.CreatedAt));
    }

    public async Task<ChangePasswordResult> ChangePasswordAsync(
        long userId,
        ChangePasswordRequest request,
        CancellationToken cancellationToken = default)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return new ChangePasswordResult(ChangePasswordStatus.UserNotFound);

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword);
        if (verification == PasswordVerificationResult.Failed)
            return new ChangePasswordResult(ChangePasswordStatus.InvalidCurrentPassword);

        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(cancellationToken);

        return new ChangePasswordResult(ChangePasswordStatus.Success);
    }

    public async Task<DeleteUserResult> DeleteAsync(long userId, CancellationToken cancellationToken = default)
    {
        var user = await db.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken);
        if (user is null)
            return new DeleteUserResult(DeleteUserStatus.UserNotFound);

        var userCommentIds = await db.Comments
            .Where(c => c.AuthorId == userId)
            .Select(c => c.Id)
            .ToListAsync(cancellationToken);

        if (userCommentIds.Count > 0)
        {
            var childReplies = await db.Comments
                .Where(c => c.ParentCommentId != null && userCommentIds.Contains(c.ParentCommentId.Value))
                .ToListAsync(cancellationToken);
            foreach (var reply in childReplies)
                reply.ParentCommentId = null;
        }

        var userComments = await db.Comments
            .Where(c => c.AuthorId == userId)
            .ToListAsync(cancellationToken);
        db.Comments.RemoveRange(userComments);

        var userPostIds = await db.Posts
            .Where(p => p.AuthorId == userId)
            .Select(p => p.Id)
            .ToListAsync(cancellationToken);
        if (userPostIds.Count > 0)
        {
            var postComments = await db.Comments
                .Where(c => userPostIds.Contains(c.PostId))
                .ToListAsync(cancellationToken);
            foreach (var c in postComments)
                c.ParentCommentId = null;
            await db.SaveChangesAsync(cancellationToken);
            db.Comments.RemoveRange(postComments);
        }

        var userPosts = await db.Posts
            .Where(p => p.AuthorId == userId)
            .ToListAsync(cancellationToken);
        db.Posts.RemoveRange(userPosts);

        var userImages = await db.Images
            .Where(i => i.UploaderId == userId)
            .ToListAsync(cancellationToken);
        db.Images.RemoveRange(userImages);

        db.Users.Remove(user);
        await db.SaveChangesAsync(cancellationToken);

        return new DeleteUserResult(DeleteUserStatus.Success);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeRegion(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
