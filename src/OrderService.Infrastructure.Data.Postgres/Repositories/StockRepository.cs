using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Repositories;

internal sealed class StockRepository(AppDbContext context) : IStockRepository
{
    public async Task<IReadOnlyList<Stock>> GetByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken) =>
        await context.Stocks
            .Where(stock => productIds.Contains(stock.ProductId))
            .ToListAsync(cancellationToken);
}
