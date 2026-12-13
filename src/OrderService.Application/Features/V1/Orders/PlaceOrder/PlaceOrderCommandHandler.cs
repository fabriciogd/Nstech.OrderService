using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Common;
using OrderService.Domain.Entities;
using OrderService.Domain.Exceptions;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Features.V1.Orders.PlaceOrder;

public sealed class PlaceOrderCommandHandler(
    ICurrentUser currentUser,
    ICustomerRepository customers,
    IProductRepository products,
    IStockRepository stocks,
    IOrderRepository orders,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<PlaceOrderCommandHandler> logger)
    : IRequestHandler<PlaceOrderCommand, OrderResponse>
{
    private const string Handler = nameof(PlaceOrderCommandHandler);

    public async Task<OrderResponse> Handle(PlaceOrderCommand request, CancellationToken cancellationToken)
    {
        var customerId = ResolveCustomer(request);

        if (!await customers.ExistsAsync(customerId, cancellationToken))
        {
            throw new NotFoundException(string.Format(Message.CustomerNotFound, customerId));
        }

        var items = request.Items!;
        var productIds = items.Select(item => item.ProductId).Distinct().ToArray();

        var catalog = (await products.GetByIdsAsync(productIds, cancellationToken)).ToDictionary(product => product.Id);
        var balances = (await stocks.GetByProductIdsAsync(productIds, cancellationToken))
            .ToDictionary(stock => stock.ProductId);

        var lines = items.Select(item => ToLine(item, catalog)).ToList();

        // A baixa só acontece na confirmação (ADR-019); aqui o estoque apenas precisa cobrir o pedido.
        foreach (var requested in lines.GroupBy(line => line.ProductId))
        {
            var quantity = requested.Sum(line => line.Quantity.Value);
            var available = balances.TryGetValue(requested.Key, out var stock) ? stock.AvailableQuantity : 0;

            if (quantity > available)
            {
                throw new InsufficientStockException(requested.Key, quantity, available);
            }
        }

        var order = Order.Place(Guid.NewGuid(), customerId, lines, Guid.NewGuid, timeProvider.GetUtcNow());

        orders.Add(order);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation(
            LogTemplate.TraceHandler,
            string.Format(Message.OrderPlaced, order.Id, order.CustomerId),
            Handler,
            nameof(Handle));

        return order.ToResponse();
    }

    private Guid ResolveCustomer(PlaceOrderCommand request)
    {
        if (currentUser.IsAdmin)
        {
            return request.CustomerId is { } id && id != Guid.Empty
                ? id
                : throw new ValidationException([
                    new ValidationFailure(nameof(PlaceOrderCommand.CustomerId), Message.OrderCustomerRequired)]);
        }

        return currentUser.CustomerId
            ?? throw new ValidationException([
                new ValidationFailure(nameof(PlaceOrderCommand.CustomerId), Message.OrderCustomerNotAllowed)]);
    }

    private static OrderLine ToLine(PlaceOrderItem item, Dictionary<Guid, Product> catalog)
    {
        if (!catalog.TryGetValue(item.ProductId, out var product))
        {
            throw new NotFoundException(string.Format(Message.ProductNotFound, item.ProductId));
        }

        return product.IsActive
            ? new OrderLine(product.Id, product.UnitPrice, Quantity.Create(item.Quantity))
            : throw new DomainException(string.Format(Message.ProductInactive, product.Id));
    }
}
