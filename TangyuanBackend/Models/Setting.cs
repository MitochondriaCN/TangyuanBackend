using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TangyuanBackend.Models;

[Table("settings")]
public class Setting
{
    [Key] [MaxLength(100)] public required string Key { get; set; }

    public required string Value { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}
