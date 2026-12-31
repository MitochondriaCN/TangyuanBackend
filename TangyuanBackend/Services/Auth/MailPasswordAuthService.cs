using System.Globalization;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using TangyuanBackend.Dtos.Auth;
using TangyuanBackend.Infra;
using TangyuanBackend.Models;
using TangyuanBackend.Models.ValueObjects;
using TangyuanBackend.Options;

namespace TangyuanBackend.Services.Auth;

public class MailPasswordAuthService(
    AppDbContext db,
    IPasswordHasher<Models.User> passwordHasher,
    IOptions<JwtOptions> jwtOptions) : IAuthService
{
    public async Task<RegisterResult> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        MailAddress mailAddress;
        Nickname nickname;
        try
        {
            mailAddress = new MailAddress(request.Email);
            nickname = new Nickname(request.Nickname);
        }
        catch (ArgumentException)
        {
            return new RegisterResult(RegisterStatus.InvalidProfile);
        }

        if (await db.Users.AnyAsync(u => u.MailAddress.Value == mailAddress.Value, cancellationToken))
            return new RegisterResult(RegisterStatus.EmailAlreadyExists);

        var now = DateTimeOffset.UtcNow;
        var user = new Models.User
        {
            MailAddress = mailAddress,
            Nickname = nickname,
            PasswordHash = string.Empty,
            Role = UserRole.User,
            AvatarGuid = request.AvatarGuid,
            PhoneNumber = NormalizeOptional(request.PhoneNumber),
            IsoRegionName = NormalizeRegion(request.IsoRegionName),
            CreatedAt = now,
            UpdatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        GetSigningCredentials();

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            return new RegisterResult(RegisterStatus.EmailAlreadyExists);
        }

        return new RegisterResult(RegisterStatus.Success, IssueToken(user));
    }

    public async Task<LoginResponse?> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await db.Users
            .SingleOrDefaultAsync(u => u.MailAddress.Value == email, cancellationToken);
        if (user is null)
            return null;

        var verification = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (verification == PasswordVerificationResult.Failed)
            return null;

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            user.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        return IssueToken(user);
    }

    private LoginResponse IssueToken(Models.User user)
    {
        var options = jwtOptions.Value;
        var now = DateTimeOffset.UtcNow;
        var expiresAt = now.AddMinutes(options.AccessTokenMinutes);
        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now.UtcDateTime,
            NotBefore = now.UtcDateTime,
            Expires = expiresAt.UtcDateTime,
            SigningCredentials = GetSigningCredentials(),
            Subject = new ClaimsIdentity([
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim(JwtRegisteredClaimNames.Email, user.MailAddress.Value),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
                new Claim("role", user.Role.ToString())
            ])
        });

        return new LoginResponse(
            token,
            expiresAt,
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

    private SigningCredentials GetSigningCredentials()
    {
        var options = jwtOptions.Value;
        if (string.IsNullOrWhiteSpace(options.Issuer)
            || string.IsNullOrWhiteSpace(options.Audience)
            || Encoding.UTF8.GetByteCount(options.Secret) < 32
            || options.AccessTokenMinutes <= 0)
        {
            throw new InvalidOperationException(
                "请配置 Jwt:Issuer、Jwt:Audience、至少 32 字节的 Jwt:Secret 和正数 Jwt:AccessTokenMinutes。");
        }

        return new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.Secret)),
            SecurityAlgorithms.HmacSha256);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? NormalizeRegion(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
}
