using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;
using TangyuanBackend.Models.ValueObjects;

namespace TangyuanBackend.Models;

[Table("categories")]
[Index("Name.Value", IsUnique = true)]
public class Category
{
    public long Id { get; set; }

    public required NonEmptyName Name { get; set; }

    [MaxLength(500)] public required string Description { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}
