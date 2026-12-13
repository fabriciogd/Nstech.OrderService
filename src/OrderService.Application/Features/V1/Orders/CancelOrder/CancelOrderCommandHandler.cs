using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Enums;
using OrderService.Domain.Resources;

namespace OrderService.Application.Features.V1.Orders.CancelOrder;

public sealed class CancelOrderCommandHandler(
    ICurrentUser currentUser,
    IOrderRepository orders,
    IStockRepository stocks,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<CancelOrderCommandHandler> logger)
    : IRequestHandler<CancelOrderCommand, OrderResponse>
{
    private const string Handler = nameof(CancelOrderCommandHandler);

    public async Task<OrderResponse> Handle(CancelOrderCommand request, CancellationToken cancellationToken)
    {
        var order = await orders.GetByIdAsync(request.Id, cancellationToken);

        // Pedido de outro cliente é indistinguível de um inexistente (ADR-014).
        if (order is null || (!currentUser.IsAdmin && order.CustomerId != currentUser.CustomerId))
        {
            throw new NotFoundException(string.Format(Message.OrderNotFound, request.Id));
        }

        // Só um pedido Confirmed teve o estoque baixado, então só ele devolve.
        var releasesStock = order.Status == OrderStatus.Confirmed;

        // Já cancelado: nada muda e o estoque não é devolvido outra vez.
        if (!order.Cancel())
        {
            return order.ToResponse();
        }

        if (releasesStock)
        {
            var productIds = order.Items.Select(item => item.ProductId).ToArray();
            var balances = (await stocks.GetByProductIdsAsync(productIds, cancellationToken))
                .ToDictionary(stock => stock.ProductId);
            var now = timeProvider.GetUtcNow();

            // Pedido e estoque seguem na mesma gravação (ADR-019).
            foreach (var item in order.Items)
            {
                balances[item.ProductId].Increase(item.Quantity.Value, now);
            }
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            LogTemplate.TraceHandler,
            string.Format(releasesStock ? Message.OrderCanceledStockReleased : Message.OrderCanceled, order.Id),
            Handler,
            nameof(Handle));

        return order.ToResponse();
    }
}
