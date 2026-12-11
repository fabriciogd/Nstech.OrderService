using System.Globalization;
using MediatR;
using OrderService.Application.Abstractions;

namespace OrderService.Application.Features.V1.Products.ListProducts;

/// <summary>Página do catálogo sem estoque; é a parte da listagem que pode vir do cache.</summary>
public sealed record ListProductCatalogQuery(int Page, int PageSize)
    : IRequest<PagedResponse<ProductCatalogResponse>>, ICacheableQuery
{
    // Implementação explícita: não vira parâmetro de query string nem aparece no Swagger.
    string ICacheableQuery.CacheKey =>
        string.Create(CultureInfo.InvariantCulture, $"v1:products:list:p{Page}:s{PageSize}");

    TimeSpan ICacheableQuery.Ttl => TimeSpan.FromMinutes(10);
}
