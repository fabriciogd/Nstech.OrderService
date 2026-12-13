using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.ListOrders;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Queries.Mappings;

namespace OrderService.Infrastructure.Data.Queries.V1.Orders;

internal sealed class ListOrdersQueryHandler(AppDbContext context, ICurrentUser currentUser)
    : IRequestHandler<ListOrdersQuery, PagedResponse<OrderSummaryResponse>>
{
    public async Task<PagedResponse<OrderSummaryResponse>> Handle(
        ListOrdersQuery request,
        CancellationToken cancellationToken)
    {
        var orders = context.Orders.AsNoTracking();

        // Cliente enxerga só os próprios pedidos, qualquer que seja o filtro enviado; administrador filtra à vontade.
        var customerId = currentUser.IsAdmin ? request.CustomerId : currentUser.CustomerId ?? Guid.Empty;

        if (customerId.HasValue)
        {
            orders = orders.Where(order => order.CustomerId == customerId.Value);
        }

        if (request.Status.HasValue)
        {
            orders = orders.Where(order => order.Status == request.Status.Value);
        }

        if (request.From.HasValue)
        {
            orders = orders.Where(order => order.CreatedAt >= request.From.Value);
        }

        if (request.To.HasValue)
        {
            orders = orders.Where(order => order.CreatedAt <= request.To.Value);
        }

        var totalCount = await orders.CountAsync(cancellationToken);

        // Mais recentes primeiro; o id desempata para a paginação ser estável.
        var items = await orders
            .OrderByDescending(order => order.CreatedAt)
            .ThenBy(order => order.Id)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .ProjectToSummary()
            .ToListAsync(cancellationToken);

        return new PagedResponse<OrderSummaryResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
