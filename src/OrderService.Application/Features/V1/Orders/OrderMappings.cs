using OrderService.Domain.Entities;

namespace OrderService.Application.Features.V1.Orders;

public static class OrderMappings
{
    public static OrderResponse ToResponse(this Order order) =>
        new(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.Total.Amount,
            order.Total.Currency.Code,
            order.CreatedAt,
            order.Items
                .Select(item => new OrderItemResponse(
                    item.ProductId,
                    item.Quantity.Value,
                    item.UnitPrice.Amount,
                    item.Subtotal.Amount))
                .ToList());
}
