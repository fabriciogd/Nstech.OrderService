using MediatR;

namespace OrderService.Application.Features.V1.Orders.PlaceOrder;

/// <param name="CustomerId">Só é lido para administradores; um cliente sempre compra para si.</param>
public sealed record PlaceOrderCommand(Guid? CustomerId, IReadOnlyList<PlaceOrderItem>? Items) : IRequest<OrderResponse>;

public sealed record PlaceOrderItem(Guid ProductId, int Quantity);
