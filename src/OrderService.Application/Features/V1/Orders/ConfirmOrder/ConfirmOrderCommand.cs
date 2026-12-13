using MediatR;
using OrderService.Application.Abstractions;

namespace OrderService.Application.Features.V1.Orders.ConfirmOrder;

/// <summary>Um cliente só confirma os próprios pedidos; o de outro cliente responde como inexistente.</summary>
public sealed record ConfirmOrderCommand(Guid Id) : IRequest<OrderResponse>, IRetryOnConcurrencyConflict;
