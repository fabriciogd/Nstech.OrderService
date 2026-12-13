using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

internal sealed class StockSeeder(TimeProvider timeProvider) : ISeeder
{
    public int Order => 4;

    public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();

        // Os saldos já descontam os pedidos Confirmed do OrderSeeder (SSD: 80 - 2); o pedido Canceled devolveu o seu.
        // Inclui um produto sem saldo (Webcam) e um com saldo baixo (Notebook), para exercitar as regras.
        Stock[] stocks =
        [
            Stock.Create(SeedIds.Products.Notebook, 3, now),
            Stock.Create(SeedIds.Products.Monitor, 25, now),
            Stock.Create(SeedIds.Products.Keyboard, 60, now),
            Stock.Create(SeedIds.Products.Mouse, 150, now),
            Stock.Create(SeedIds.Products.Headset, 40, now),
            Stock.Create(SeedIds.Products.Webcam, 0, now),
            Stock.Create(SeedIds.Products.Dock, 18, now),
            Stock.Create(SeedIds.Products.Ssd, 78, now),
            Stock.Create(SeedIds.Products.Chair, 12, now),
            Stock.Create(SeedIds.Products.Printer, 5, now)
        ];

        var ids = stocks.Select(stock => stock.ProductId).ToArray();
        var existing = await context.Stocks
            .Where(stock => ids.Contains(stock.ProductId))
            .Select(stock => stock.ProductId)
            .ToListAsync(cancellationToken);

        context.Stocks.AddRange(stocks.Where(stock => !existing.Contains(stock.ProductId)));
    }
}
