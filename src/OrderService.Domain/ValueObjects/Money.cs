using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Valor não negativo em uma moeda.</summary>
public sealed record Money
{
    public const int Precision = 18;
    public const int Scale = 2;

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public Currency Currency { get; }

    public static Money Create(decimal amount, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (amount < 0)
        {
            throw new DomainException(Message.MoneyNegative);
        }

        // Recusa em vez de arredondar: o banco arredondaria em silêncio.
        return decimal.Round(amount, Scale) == amount
            ? new Money(amount, currency)
            : throw new DomainException(string.Format(Message.MoneyTooManyDecimals, Scale));
    }
}
