using OrderService.Application.Features.V1.Orders;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Data.Queries.Mappings;

internal static class OrderProjections
{
    public static IQueryable<OrderSummaryResponse> ProjectToSummary(this IQueryable<Order> orders) =>
        orders.Select(order => new OrderSummaryResponse(
            order.Id,
            order.CustomerId,
            order.Status.ToString(),
            order.Total.Amount,
            order.Total.Currency.Code,
            order.CreatedAt,
            order.Items.Count));
}
