using MediatR;

namespace OrderService.Application.Features.V1.Orders.GetOrderById;

/// <summary>Um cliente só enxerga os próprios pedidos; o de outro cliente responde como inexistente.</summary>
public sealed record GetOrderByIdQuery(Guid Id) : IRequest<OrderResponse>;
