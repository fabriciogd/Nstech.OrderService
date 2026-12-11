namespace OrderService.Application.Features.V1.Products;

public sealed record ProductResponse(
    Guid Id,
    string Sku,
    string Name,
    decimal UnitPrice,
    string Currency,
    bool IsActive,
    int AvailableQuantity);
