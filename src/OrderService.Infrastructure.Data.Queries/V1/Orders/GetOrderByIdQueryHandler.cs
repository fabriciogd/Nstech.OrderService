using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.GetOrderById;
using OrderService.Domain.Resources;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Queries.V1.Orders;

internal sealed class GetOrderByIdQueryHandler(AppDbContext context, ICurrentUser currentUser)
    : IRequestHandler<GetOrderByIdQuery, OrderResponse>
{
    public async Task<OrderResponse> Handle(GetOrderByIdQuery request, CancellationToken cancellationToken)
    {
        var orders = context.Orders.AsNoTracking().Where(order => order.Id == request.Id);

        // Pedido de outro cliente é indistinguível de um inexistente (ADR-014).
        if (!currentUser.IsAdmin)
        {
            var customerId = currentUser.CustomerId;
            orders = orders.Where(order => order.CustomerId == customerId);
        }

        // As linhas vêm numa única consulta; o mapeamento é o mesmo da criação do pedido.
        var order = await orders
            .Include(order => order.Items)
            .AsSplitQuery()
            .SingleOrDefaultAsync(cancellationToken);

        return order?.ToResponse()
            ?? throw new NotFoundException(
                string.Format(CultureInfo.InvariantCulture, Message.OrderNotFound, request.Id));
    }
}
