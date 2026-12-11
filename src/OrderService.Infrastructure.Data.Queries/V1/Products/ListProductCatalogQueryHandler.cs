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

        // Em long: uma página muito alta estouraria o int e viraria um deslocamento negativo.
        var offset = (request.Page - 1L) * request.PageSize;

        var items = offset < totalCount
            ? await context.Products
                .AsNoTracking()
                // O id desempata nomes iguais e mantém as páginas estáveis.
                .OrderBy(product => product.Name)
                .ThenBy(product => product.Id)
                .Skip((int)offset)
                .Take(request.PageSize)
                .ProjectToCatalogResponse()
                .ToListAsync(cancellationToken)
            : [];

        return new PagedResponse<ProductCatalogResponse>(items, request.Page, request.PageSize, totalCount);
    }
}
