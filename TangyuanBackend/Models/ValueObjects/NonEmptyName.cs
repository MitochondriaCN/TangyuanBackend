using System.ComponentModel.DataAnnotations.Schema;

namespace TangyuanBackend.Models.ValueObjects;

[ComplexType]
public record NonEmptyName
{
    public const int MaxLength = 50;

    public string Value { get; private set; }

    public NonEmptyName(string value)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        value = value.Trim();
        if (value.Length > MaxLength)
            throw new ArgumentOutOfRangeException(nameof(value), "名称长度不能超过 50 个字符。");

        Value = value;
    }
}
