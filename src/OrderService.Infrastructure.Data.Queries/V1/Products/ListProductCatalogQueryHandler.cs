using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Application.Features.V1.Products.ListProducts;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Queries.Mappings;

namespace OrderService.Infrastructure.Data.Queries.V1.Products;

internal sealed class ListProductCatalogQueryHandler(AppDbContext context)
    : IRequestHandler<ListProductCatalogQuery, PagedResponse<ProductCatalogResponse>>
{
    public async Task<PagedResponse<ProductCatalogResponse>> Handle(
        ListProductCatalogQuery request,
        CancellationToken cancellationToken)
    {
        var totalCount = await context.Products.CountAsync(cancellationToken);

        // Cabe em int: o validator limita a página a ListProductsQuery.MaxPage.
        var offset = (request.Page - 1) * request.PageSize;

        var items = offset < totalCount
            ? await context.Products
                .AsNoTracking()
                // O id desempata nomes iguais e mantém as páginas estáveis.
                .OrderBy(product => product.Name)
                .ThenBy(product => product.Id)
                .Skip(offset)
                .Take(request.PageSize)
                .ProjectToCatalogResponse()
                .ToListAsync(cancellationToken)
            : [];

        return new PagedResponse<ProductCatalogResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
