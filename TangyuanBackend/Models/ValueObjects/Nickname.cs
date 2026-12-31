using System.ComponentModel.DataAnnotations.Schema;

namespace TangyuanBackend.Models.ValueObjects;

[ComplexType]
public record Nickname
{
    public const int MaxLength = 20;

    public string Value { get; private set; }

    public Nickname(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        value = value.Trim();
        if (value.Length > MaxLength)
            throw new ArgumentOutOfRangeException(nameof(value), "昵称长度不能超过 20 个字符。");

        Value = value;
    }
}
