using MediatR;

namespace OrderService.Application.Features.V1.Products.ListProducts;

public sealed record ListProductsQuery(int Page = 1, int PageSize = ListProductsQuery.DefaultPageSize)
    : IRequest<PagedResponse<ProductResponse>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    /// <summary>Mantém o deslocamento <c>(Page - 1) * PageSize</c> dentro de um <c>int</c>.</summary>
    public const int MaxPage = int.MaxValue / MaxPageSize;
}
