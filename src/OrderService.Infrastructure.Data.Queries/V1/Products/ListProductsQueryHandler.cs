using MediatR;
using Microsoft.EntityFrameworkCore;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Application.Features.V1.Products.ListProducts;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Queries.V1.Products;

/// <summary>
/// A página do catálogo pode vir do cache; o estoque é sempre lido do banco, numa única consulta
/// para a página inteira.
/// </summary>
internal sealed class ListProductsQueryHandler(ISender sender, AppDbContext context)
    : IRequestHandler<ListProductsQuery, PagedResponse<ProductResponse>>
{
    public async Task<PagedResponse<ProductResponse>> Handle(
        ListProductsQuery request,
        CancellationToken cancellationToken)
    {
        var catalog = await sender.Send(new ListProductCatalogQuery(request.Page, request.PageSize), cancellationToken);

        var ids = catalog.Items.Select(product => product.Id).ToList();
        var quantities = ids.Count == 0
            ? []
            : await context.Stocks
                .AsNoTracking()
                .Where(stock => ids.Contains(stock.ProductId))
                .ToDictionaryAsync(stock => stock.ProductId, stock => stock.AvailableQuantity, cancellationToken);

        var items = catalog.Items
            .Select(product => product.WithAvailableQuantity(quantities.GetValueOrDefault(product.Id)))
            .ToList();

        return new PagedResponse<ProductResponse>(items, catalog.Page, catalog.PageSize, catalog.TotalCount);
    }
}
