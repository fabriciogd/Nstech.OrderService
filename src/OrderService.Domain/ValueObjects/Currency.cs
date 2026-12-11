using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Código ISO 4217, sempre em maiúsculas. Valida o formato, não a lista de moedas existentes.</summary>
public sealed record Currency
{
    public const int Length = 3;

    private Currency(string code) => Code = code;

    public string Code { get; }

    public static Currency Create(string code)
    {
        var trimmed = code?.Trim() ?? string.Empty;

        return trimmed.Length == Length && trimmed.All(char.IsAsciiLetter)
            ? new Currency(trimmed.ToUpperInvariant())
            : throw new DomainException(Message.CurrencyInvalid);
    }

    public override string ToString() => Code;
}
