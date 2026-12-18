using System.Text.RegularExpressions;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.ValueObjects;

public sealed partial record Sku
{
    public const int MinLength = 3;
    public const int MaxLength = 32;

    private Sku(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Sku Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("SKU cannot be empty.");
        }

        var normalized = value.Trim().ToUpperInvariant();

        if (normalized.Length is < MinLength or > MaxLength)
        {
            throw new DomainException($"SKU length must be between {MinLength} and {MaxLength} characters.");
        }

        if (!SkuPattern().IsMatch(normalized))
        {
            throw new DomainException("SKU may only contain uppercase letters, digits, and hyphens.");
        }

        return new Sku(normalized);
    }

    public override string ToString() => Value;

    [GeneratedRegex("^[A-Z0-9-]+$", RegexOptions.CultureInvariant)]
    private static partial Regex SkuPattern();
}
