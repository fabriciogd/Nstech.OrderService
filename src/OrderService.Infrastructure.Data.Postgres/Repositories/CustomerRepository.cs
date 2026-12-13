using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Repositories;

internal sealed class CustomerRepository(AppDbContext context) : ICustomerRepository
{
    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) =>
        context.Customers.AnyAsync(customer => customer.Id == id, cancellationToken);
}
