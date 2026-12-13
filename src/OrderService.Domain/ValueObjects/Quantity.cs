using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Domain.ValueObjects;

/// <summary>Quantidade de itens; sempre maior que zero.</summary>
public sealed record Quantity
{
    private Quantity(int value) => Value = value;

    public int Value { get; }

    public static Quantity Create(int value) =>
        value > 0 ? new Quantity(value) : throw new DomainException(Message.InvalidQuantity);

    public override string ToString() => Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
}
