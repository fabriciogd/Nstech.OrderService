using OrderService.Application.Features.V1.Products;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Data.Queries.Mappings;

internal static class ProductProjections
{
    public static IQueryable<ProductCatalogResponse> ProjectToCatalogResponse(this IQueryable<Product> products) =>
        products.Select(product => new ProductCatalogResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.UnitPrice.Amount,
            product.UnitPrice.Currency.Code,
            product.IsActive));

    /// <summary>Produto sem linha de estoque conta como zero unidades.</summary>
    public static IQueryable<ProductResponse> ProjectToResponse(
        this IQueryable<Product> products,
        IQueryable<Stock> stocks) =>
        products.Select(product => new ProductResponse(
            product.Id,
            product.Sku,
            product.Name,
            product.UnitPrice.Amount,
            product.UnitPrice.Currency.Code,
            product.IsActive,
            stocks
                .Where(stock => stock.ProductId == product.Id)
                .Select(stock => stock.AvailableQuantity)
                .FirstOrDefault()));
}
