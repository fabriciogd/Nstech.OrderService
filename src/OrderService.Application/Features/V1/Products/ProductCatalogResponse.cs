namespace OrderService.Application.Features.V1.Products;

/// <summary>Dados do catálogo, sem o estoque: é o que a listagem guarda no cache.</summary>
public sealed record ProductCatalogResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal UnitPrice,
    string Currency,
    bool IsActive)
{
    public ProductResponse WithAvailableQuantity(int availableQuantity) =>
        new(Id, Sku, Name, UnitPrice, Currency, IsActive, availableQuantity);
}
