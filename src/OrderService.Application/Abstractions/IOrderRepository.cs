using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;

public interface IOrderRepository
{
    /// <summary>Apenas marca para inclusão; a gravação acontece em <see cref="IUnitOfWork"/>.</summary>
    void Add(Order order);

    /// <summary>Carrega o pedido com os itens, rastreado, para alterá-lo. <c>null</c> se não existir.</summary>
    Task<Order?> GetByIdAsync(Guid id, CancellationToken cancellationToken);
}
