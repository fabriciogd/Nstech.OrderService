using MediatR;
using OrderService.Application.Abstractions;

namespace OrderService.Application.Features.V1.Orders.CancelOrder;

/// <summary>Um cliente só cancela os próprios pedidos; o de outro cliente responde como inexistente.</summary>
public sealed record CancelOrderCommand(Guid Id) : IRequest<OrderResponse>, IRetryOnConcurrencyConflict;
