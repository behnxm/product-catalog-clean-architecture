using System.Text.RegularExpressions;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.ValueObjects;

public sealed partial record Slug
{
    public const int MinLength = 2;
    public const int MaxLength = 150;

    private Slug(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Slug Create(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException("Slug cannot be empty.");
        }

        var normalized = value.Trim().ToLowerInvariant();
        normalized = WhitespaceOrUnderscorePattern().Replace(normalized, "-");
        normalized = ConsecutiveHyphensPattern().Replace(normalized, "-");
        normalized = normalized.Trim('-');

        if (normalized.Length is < MinLength or > MaxLength)
        {
            throw new DomainException($"Slug length must be between {MinLength} and {MaxLength} characters.");
        }

        if (!SlugPattern().IsMatch(normalized))
        {
            throw new DomainException("Slug may only contain lowercase alphanumeric segments separated by single hyphens.");
        }

        return new Slug(normalized);
    }

    public override string ToString() => Value;

    [GeneratedRegex(@"[\s_]+", RegexOptions.CultureInvariant)]
    private static partial Regex WhitespaceOrUnderscorePattern();

    [GeneratedRegex(@"-{2,}", RegexOptions.CultureInvariant)]
    private static partial Regex ConsecutiveHyphensPattern();

    [GeneratedRegex(@"^[a-z0-9]+(?:-[a-z0-9]+)*$", RegexOptions.CultureInvariant)]
    private static partial Regex SlugPattern();
}
