using OrderService.Domain.Common;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

/// <summary>Linha do pedido. O preço é um retrato do momento da compra: mudar o catálogo não altera pedidos feitos.</summary>
public sealed class OrderItem : IEntity
{
    private OrderItem()
    {
    }

    public Guid Id { get; private set; }

    public Guid ProductId { get; private set; }

    public Money UnitPrice { get; private set; } = null!;

    public Quantity Quantity { get; private set; } = null!;

    public Money Subtotal => Money.Create(UnitPrice.Amount * Quantity.Value, UnitPrice.Currency);

    internal static OrderItem Create(Guid id, Guid productId, Money unitPrice, Quantity quantity) =>
        new() { Id = id, ProductId = productId, UnitPrice = unitPrice, Quantity = quantity };

    internal OrderItem WithQuantity(Quantity quantity) =>
        new() { Id = Id, ProductId = ProductId, UnitPrice = UnitPrice, Quantity = quantity };
}
