using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;

public interface IProductRepository
{
    Task<IReadOnlyList<Product>> GetByIdsAsync(IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken);
}
