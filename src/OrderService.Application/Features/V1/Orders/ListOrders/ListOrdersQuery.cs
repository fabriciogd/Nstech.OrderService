using MediatR;
using OrderService.Domain.Enums;

namespace OrderService.Application.Features.V1.Orders.ListOrders;

/// <param name="CustomerId">Só vale para administradores; um cliente sempre lista os próprios pedidos.</param>
/// <param name="Status">Estado do pedido.</param>
/// <param name="From">Criado a partir deste instante (inclusive).</param>
/// <param name="To">Criado até este instante (inclusive).</param>
public sealed record ListOrdersQuery(
    Guid? CustomerId = null,
    OrderStatus? Status = null,
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    int Page = 1,
    int PageSize = ListOrdersQuery.DefaultPageSize)
    : IRequest<PagedResponse<OrderSummaryResponse>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Mantém o deslocamento <c>(Page - 1) * PageSize</c> dentro de um <c>int</c>.</summary>
    public const int MaxPage = int.MaxValue / MaxPageSize;
}
