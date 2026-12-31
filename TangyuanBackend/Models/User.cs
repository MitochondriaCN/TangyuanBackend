using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Models.ValueObjects;

namespace TangyuanBackend.Models;

[Table("users")]
[Index("MailAddress.Value", IsUnique = true)]
public class User
{
    public long Id { get; set; }

    public required MailAddress MailAddress { get; set; }

    public required Nickname Nickname { get; set; }

    public required string PasswordHash { get; set; }

    public UserRole Role { get; set; } = UserRole.User;

    public Guid? AvatarGuid { get; set; }

    [MaxLength(32)] public string? PhoneNumber { get; set; }

    [MaxLength(8)] public string? IsoRegionName { get; set; }

    [MaxLength(300)] public string? Bio { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}

public enum UserRole
{
    User = 0,
    Moderator = 10,
    Admin = 20
}
