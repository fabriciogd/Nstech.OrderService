using OrderService.Domain.Common;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

public sealed class Order : IEntity
{
    private readonly List<OrderItem> _items = [];

    private Order()
    {
    }

    public Guid Id { get; private set; }

    public Guid CustomerId { get; private set; }

    public OrderStatus Status { get; private set; }

    public Money Total { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    public IReadOnlyList<OrderItem> Items => _items;

    /// <summary>Cria o pedido em <see cref="OrderStatus.Placed"/>. Linhas do mesmo produto são somadas.</summary>
    public static Order Place(
        Guid id,
        Guid customerId,
        IEnumerable<OrderLine> lines,
        Func<Guid> newItemId,
        DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(lines);
        ArgumentNullException.ThrowIfNull(newItemId);

        if (id == Guid.Empty)
        {
            throw new DomainException(Message.OrderIdRequired);
        }

        if (customerId == Guid.Empty)
        {
            throw new DomainException(Message.CustomerIdRequired);
        }

        var items = Consolidate(lines, newItemId);

        if (items.Count == 0)
        {
            throw new DomainException(Message.OrderWithoutItems);
        }

        var currency = items[0].UnitPrice.Currency;

        if (items.Any(item => item.UnitPrice.Currency != currency))
        {
            throw new DomainException(Message.OrderMixedCurrencies);
        }

        var order = new Order
        {
            Id = id,
            CustomerId = customerId,
            Status = OrderStatus.Placed,
            CreatedAt = now.ToUniversalTime(),
            Total = Money.Create(items.Sum(item => item.Subtotal.Amount), currency)
        };

        order._items.AddRange(items);

        return order;
    }

    /// <summary>
    /// Confirma o pedido. Idempotente: um pedido já confirmado não muda e devolve <c>false</c>; cancelado não confirma.
    /// </summary>
    /// <returns><c>true</c> quando o estado mudou nesta chamada.</returns>
    public bool Confirm()
    {
        switch (Status)
        {
            case OrderStatus.Confirmed:
                return false;
            case OrderStatus.Canceled:
                throw new DomainException(string.Format(Message.OrderCanceledCannotConfirm, Id));
            default:
                Status = OrderStatus.Confirmed;

                return true;
        }
    }

    /// <summary>Cancela o pedido. Idempotente: um pedido já cancelado não muda e devolve <c>false</c>.</summary>
    /// <returns><c>true</c> quando o estado mudou nesta chamada.</returns>
    public bool Cancel()
    {
        if (Status == OrderStatus.Canceled)
        {
            return false;
        }

        Status = OrderStatus.Canceled;

        return true;
    }

    private static List<OrderItem> Consolidate(IEnumerable<OrderLine> lines, Func<Guid> newItemId)
    {
        var items = new List<OrderItem>();

        foreach (var line in lines)
        {
            if (line.ProductId == Guid.Empty)
            {
                throw new DomainException(Message.ProductIdRequired);
            }

            var index = items.FindIndex(item => item.ProductId == line.ProductId);

            if (index < 0)
            {
                items.Add(OrderItem.Create(newItemId(), line.ProductId, line.UnitPrice, line.Quantity));
                continue;
            }

            var existing = items[index];

            // Mesmo produto com preços diferentes não se consolida: o retrato do preço seria ambíguo.
            if (existing.UnitPrice != line.UnitPrice)
            {
                throw new DomainException(string.Format(Message.OrderConflictingPrices, line.ProductId));
            }

            var total = (long)existing.Quantity.Value + line.Quantity.Value;

            if (total > int.MaxValue)
            {
                throw new DomainException(Message.OrderQuantityOverflow);
            }

            items[index] = existing.WithQuantity(Quantity.Create((int)total));
        }

        return items;
    }
}

/// <summary>Produto, preço vigente e quantidade pedida, antes de virar <see cref="OrderItem"/>.</summary>
public sealed record OrderLine(Guid ProductId, Money UnitPrice, Quantity Quantity);
