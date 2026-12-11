using MediatR;

namespace OrderService.Application.Features.V1.Products.ListProducts;

public sealed record ListProductsQuery(int Page = 1, int PageSize = ListProductsQuery.DefaultPageSize)
    : IRequest<PagedResponse<ProductResponse>>
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}
