using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace TangyuanBackend.Models;

public static class PostSections
{
    public const int Notice = 0;

    public const int Normal = 1;
}

[Table("posts")]
[Index(nameof(SectionId), nameof(IsVisible), nameof(CreatedAt))]
[Index(nameof(CategoryId), nameof(IsVisible), nameof(CreatedAt))]
[Index(nameof(AuthorId), nameof(CreatedAt))]
public class Post
{
    public long Id { get; set; }

    public long AuthorId { get; set; }

    public required User Author { get; set; }

    public long CategoryId { get; set; }

    public required Category Category { get; set; }

    public int SectionId { get; set; } = PostSections.Normal;

    [MaxLength(2000)] public required string Content { get; set; }

    public Guid? Image1Guid { get; set; }

    public Guid? Image2Guid { get; set; }

    public Guid? Image3Guid { get; set; }

    public bool IsVisible { get; set; } = true;

    public required DateTimeOffset CreatedAt { get; set; }
}
