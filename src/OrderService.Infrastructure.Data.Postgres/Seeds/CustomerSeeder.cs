using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

internal sealed class CustomerSeeder(TimeProvider timeProvider) : ISeeder
{
    public int Order => 1;

    public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        Customer[] customers =
        [
            Customer.Create(SeedIds.Customers.Ana, "Ana Souza", "ana.souza@example.com", now),
            Customer.Create(SeedIds.Customers.Bruno, "Bruno Lima", "bruno.lima@example.com", now),
            Customer.Create(SeedIds.Customers.Carla, "Carla Mendes", "carla.mendes@example.com", now)
        ];

        var ids = customers.Select(customer => customer.Id).ToArray();
        var existing = await context.Customers
            .Where(customer => ids.Contains(customer.Id))
            .Select(customer => customer.Id)
            .ToListAsync(cancellationToken);

        context.Customers.AddRange(customers.Where(customer => !existing.Contains(customer.Id)));
    }
}
