using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

/// <summary>
/// Um pedido <c>Placed</c> por cliente, mais um <c>Confirmed</c> e um <c>Canceled</c>. O <c>StockSeeder</c> já traz os
/// saldos coerentes: o confirmado está baixado e o cancelado (confirmado e depois cancelado) foi devolvido.
/// </summary>
internal sealed class OrderSeeder(TimeProvider timeProvider) : ISeeder
{
    public int Order => 5;

    public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        var ids = new[] { SeedIds.Orders.Ana, SeedIds.Orders.Bruno, SeedIds.Orders.Carla, SeedIds.Orders.BrunoConfirmed, SeedIds.Orders.CarlaCanceled };
        var existing = await context.Orders
            .Where(order => ids.Contains(order.Id))
            .Select(order => order.Id)
            .ToListAsync(cancellationToken);

        var productIds = new[] { SeedIds.Products.Keyboard, SeedIds.Products.Mouse, SeedIds.Products.Monitor, SeedIds.Products.Headset, SeedIds.Products.Ssd, SeedIds.Products.Dock };
        var prices = await context.Products
            .Where(product => productIds.Contains(product.Id))
            .ToDictionaryAsync(product => product.Id, product => product.UnitPrice, cancellationToken);

        Add(SeedIds.Orders.Ana, SeedIds.Customers.Ana, now.AddDays(-2),
            Line(SeedIds.Products.Keyboard, 2), Line(SeedIds.Products.Mouse, 1));
        Add(SeedIds.Orders.Bruno, SeedIds.Customers.Bruno, now.AddDays(-1), Line(SeedIds.Products.Monitor, 1));
        Add(SeedIds.Orders.Carla, SeedIds.Customers.Carla, now.AddHours(-3), Line(SeedIds.Products.Headset, 2));

        Add(SeedIds.Orders.BrunoConfirmed, SeedIds.Customers.Bruno, now.AddDays(-5),
            Line(SeedIds.Products.Ssd, 2)).Confirm();
        Add(SeedIds.Orders.CarlaCanceled, SeedIds.Customers.Carla, now.AddDays(-4),
            Line(SeedIds.Products.Dock, 1)).Cancel();

        OrderLine Line(Guid productId, int quantity) => new(productId, prices[productId], Quantity.Create(quantity));

        Domain.Entities.Order Add(Guid id, Guid customerId, DateTimeOffset createdAt, params OrderLine[] lines)
        {
            var order = Domain.Entities.Order.Place(id, customerId, lines, Guid.NewGuid, createdAt);

            if (!existing.Contains(id))
            {
                context.Orders.Add(order);
            }

            return order;
        }
    }
}
