using OrderService.Domain.Common;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Resources;

namespace OrderService.Domain.Entities;

/// <summary>Quantidade disponível de um produto; muda a cada pedido, por isso fica fora do catálogo.</summary>
public sealed class Stock : IEntity
{
    private Stock()
    {
    }

    /// <summary>É também a chave: cada produto tem no máximo um estoque.</summary>
    public Guid ProductId { get; private set; }

    public int AvailableQuantity { get; private set; }

    public DateTimeOffset UpdatedAt { get; private set; }

    public static Stock Create(Guid productId, int availableQuantity, DateTimeOffset now)
    {
        if (productId == Guid.Empty)
        {
            throw new DomainException(Message.ProductIdRequired);
        }

        if (availableQuantity < 0)
        {
            throw new DomainException(Message.StockQuantityNegative);
        }

        return new Stock
        {
            ProductId = productId,
            AvailableQuantity = availableQuantity,
            UpdatedAt = now.ToUniversalTime()
        };
    }

    /// <summary>Baixa <paramref name="quantity"/>; sem saldo suficiente, nada muda.</summary>
    public void Decrease(int quantity, DateTimeOffset now)
    {
        EnsurePositive(quantity);

        if (quantity > AvailableQuantity)
        {
            throw new InsufficientStockException(ProductId, quantity, AvailableQuantity);
        }

        AvailableQuantity -= quantity;
        UpdatedAt = now.ToUniversalTime();
    }

    /// <summary>Devolve <paramref name="quantity"/> ao saldo.</summary>
    public void Increase(int quantity, DateTimeOffset now)
    {
        EnsurePositive(quantity);

        if (quantity > int.MaxValue - AvailableQuantity)
        {
            throw new DomainException(Message.StockQuantityOverflow);
        }

        AvailableQuantity += quantity;
        UpdatedAt = now.ToUniversalTime();
    }

    private static void EnsurePositive(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainException(Message.InvalidQuantity);
        }
    }
}
