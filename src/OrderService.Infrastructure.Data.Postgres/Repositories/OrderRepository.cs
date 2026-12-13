using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Repositories;

internal sealed class OrderRepository(AppDbContext context) : IOrderRepository
{
    public void Add(Order order) => context.Orders.Add(order);

    public Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Orders.Include(order => order.Items).SingleOrDefaultAsync(order => order.Id == id, cancellationToken);
}
