using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;

public interface IStockRepository
{
    Task<IReadOnlyList<Stock>> GetByProductIdsAsync(
        IReadOnlyCollection<Guid> productIds,
        CancellationToken cancellationToken);
}
