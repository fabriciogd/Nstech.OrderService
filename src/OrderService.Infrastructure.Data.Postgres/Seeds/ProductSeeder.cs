using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

internal sealed class ProductSeeder(TimeProvider timeProvider) : ISeeder
{
    public int Order => 3;

    public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var now = timeProvider.GetUtcNow();
        var currency = Currency.Create("BRL");

        Product[] products =
        [
            NewProduct(SeedIds.Products.Notebook, "NOTE-14", "Notebook 14\"", 4299.90m),
            NewProduct(SeedIds.Products.Monitor, "MON-27", "Monitor 27\"", 1599.00m),
            NewProduct(SeedIds.Products.Keyboard, "KEY-MEC", "Teclado mecânico", 349.90m),
            NewProduct(SeedIds.Products.Mouse, "MOU-WL", "Mouse sem fio", 129.90m),
            NewProduct(SeedIds.Products.Headset, "HEAD-USB", "Headset USB", 249.50m),
            NewProduct(SeedIds.Products.Webcam, "CAM-FHD", "Webcam Full HD", 219.00m),
            NewProduct(SeedIds.Products.Dock, "DOCK-USBC", "Dock USB-C", 689.00m),
            NewProduct(SeedIds.Products.Ssd, "SSD-1TB", "SSD NVMe 1 TB", 459.90m),
            NewProduct(SeedIds.Products.Chair, "CHAIR-ERG", "Cadeira ergonômica", 1249.00m),
            NewProduct(SeedIds.Products.Printer, "PRINT-LAS", "Impressora laser", 999.00m, isActive: false)
        ];

        var ids = products.Select(product => product.Id).ToArray();
        var existing = await context.Products
            .Where(product => ids.Contains(product.Id))
            .Select(product => product.Id)
            .ToListAsync(cancellationToken);

        context.Products.AddRange(products.Where(product => !existing.Contains(product.Id)));

        Product NewProduct(Guid id, string sku, string name, decimal price, bool isActive = true) =>
            Product.Create(id, sku, name, Money.Create(price, currency), now, isActive);
    }
}
