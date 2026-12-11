using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;

namespace OrderService.Infrastructure.Data.Postgres.Configurations;

internal sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", table => table.HasCheckConstraint("ck_products_unit_price", "unit_price > 0"));
        builder.HasKey(product => product.Id);
        builder.Property(product => product.Id).ValueGeneratedNever();
        builder.Property(product => product.Sku).HasMaxLength(Product.SkuMaxLength).IsRequired();
        builder.Property(product => product.Name).HasMaxLength(Product.NameMaxLength).IsRequired();
        builder.ComplexProperty(product => product.UnitPrice, price =>
        {
            price.Property(money => money.Amount)
                .HasColumnName("unit_price")
                .HasPrecision(Money.Precision, Money.Scale);
            price.Property(money => money.Currency)
                .HasColumnName("currency")
                .HasConversion(currency => currency.Code, code => Currency.Create(code))
                .HasMaxLength(Currency.Length);
        });
        builder.Property(product => product.IsActive).IsRequired();
        builder.Property(product => product.CreatedAt).IsRequired();
        builder.HasIndex(product => product.Sku).IsUnique();
    }
}
