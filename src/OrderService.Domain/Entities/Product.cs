using OrderService.Domain.Common;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Domain.Entities;

/// <summary>Item do catálogo; a quantidade disponível pertence ao estoque, não ao produto.</summary>
public sealed class Product : IEntity
{
    public const int SkuMaxLength = 50;
    public const int NameMaxLength = 200;

    // O EF Core não injeta tipos complexos (UnitPrice) pelo construtor.
    private Product()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Sempre em maiúsculas, para que a unicidade não dependa da grafia.</summary>
    public string Sku { get; private set; } = null!;

    public string Name { get; private set; } = null!;

    public Money UnitPrice { get; private set; } = null!;

    public bool IsActive { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public static Product Create(
        Guid id,
        string sku,
        string name,
        Money unitPrice,
        DateTimeOffset now,
        bool isActive = true)
    {
        ArgumentNullException.ThrowIfNull(unitPrice);

        if (id == Guid.Empty)
        {
            throw new DomainException(Message.ProductIdRequired);
        }

        if (unitPrice.Amount == 0)
        {
            throw new DomainException(Message.ProductPriceInvalid);
        }

        return new Product
        {
            Id = id,
            Sku = Normalize(sku, SkuMaxLength, Message.ProductSkuRequired, Message.ProductSkuTooLong)
                .ToUpperInvariant(),
            Name = Normalize(name, NameMaxLength, Message.ProductNameRequired, Message.ProductNameTooLong),
            UnitPrice = unitPrice,
            IsActive = isActive,
            CreatedAt = now.ToUniversalTime()
        };
    }

    private static string Normalize(string value, int maxLength, string requiredMessage, string tooLongMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new DomainException(requiredMessage);
        }

        var trimmed = value.Trim();

        return trimmed.Length <= maxLength
            ? trimmed
            : throw new DomainException(string.Format(tooLongMessage, maxLength));
    }
}
