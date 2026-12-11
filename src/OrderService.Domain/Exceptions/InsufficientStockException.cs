using OrderService.Domain.Common;
using Texts = OrderService.Domain.Resources.Message;

namespace OrderService.Domain.Exceptions;

/// <summary>Pedido de baixa maior que a quantidade disponível.</summary>
public sealed class InsufficientStockException(Guid productId, int requested, int available)
    : DomainException(string.Format(Texts.InsufficientStock, productId, requested, available))
{
    public Guid ProductId { get; } = productId;

    public int Requested { get; } = requested;

    public int Available { get; } = available;
}
