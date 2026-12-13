using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Orders.ConfirmOrder;

public sealed class ConfirmOrderCommandHandler(
    ICurrentUser currentUser,
    IOrderRepository orders,
    IStockRepository stocks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<ConfirmOrderCommandHandler> logger)
    : IRequestHandler<ConfirmOrderCommand, OrderResponse>
{
    private const string Handler = nameof(ConfirmOrderCommandHandler);

    public async Task<OrderResponse> Handle(ConfirmOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.Id, cancellationToken);

        // Pedido de outro cliente é indistinguível de um inexistente (ADR-014).
        if (order is null || (!currentUser.IsAdmin && order.CustomerId != currentUser.CustomerId))
        {
            throw new NotFoundException(string.Format(Message.OrderNotFound, request.Id));
        }

        // Já confirmado: nada muda e o estoque não é baixado outra vez.
        if (!order.Confirm())
        {
            return order.ToResponse();
        }

        var productIds = order.Items.Select(item => item.ProductId).ToArray();
        var balances = (await stocks.GetByProductIdsAsync(productIds, cancellationToken))
            .ToDictionary(stock => stock.ProductId);
        var now = timeProvider.GetUtcNow();

        // Revalida e baixa; uma única gravação leva o pedido e o estoque juntos (ADR-019).
        foreach (var item in order.Items)
        {
            if (!balances.TryGetValue(item.ProductId, out var stock))
            {
                throw new InsufficientStockException(item.ProductId, item.Quantity.Value, 0);
            }

            stock.Decrease(item.Quantity.Value, now);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            LogTemplate.TraceHandler,
            string.Format(Message.OrderConfirmed, order.Id),
            Handler,
            nameof(Handle));

        return order.ToResponse();
    }
}
