using ProductCatalog.Domain.Enums;
using ProductCatalog.Domain.Exceptions;

namespace ProductCatalog.Domain.ValueObjects;

public sealed record Money
{
    private Money()
    {
    }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; private set; }

    public Currency Currency { get; private set; }

    public static Money Create(decimal amount, Currency currency = Currency.USD)
    {
        if (amount < 0)
        {
            throw new DomainException("Monetary amount cannot be negative.");
        }

        if (!Enum.IsDefined(currency))
        {
            throw new DomainException($"Unsupported currency '{currency}'.");
        }

        var roundedAmount = Math.Round(amount, 2, MidpointRounding.AwayFromZero);
        return new Money(roundedAmount, currency);
    }

    public static Money Zero(Currency currency = Currency.USD) => Create(0m, currency);

    public Money Add(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);

        if (Currency != other.Currency)
        {
            throw new DomainException(
                $"Cannot add monetary amounts with differing currencies ({Currency} vs {other.Currency}).");
        }

        return Create(Amount + other.Amount, Currency);
    }
}
