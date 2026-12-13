using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;

namespace OrderService.Infrastructure.Data.Postgres.Configurations;

internal sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.ToTable("order_items", table => table.HasCheckConstraint("ck_order_items_quantity", "quantity > 0"));
        builder.HasKey(item => item.Id);
        builder.Property(item => item.Id).ValueGeneratedNever();
        builder.Property<Guid>("OrderId").IsRequired();
        builder.Property(item => item.Quantity)
            .HasConversion(quantity => quantity.Value, value => Quantity.Create(value))
            .IsRequired();

        // Retrato do preço no momento da compra.
        builder.ComplexProperty(item => item.UnitPrice, price =>
        {
            price.Property(money => money.Amount)
                .HasColumnName("unit_price")
                .HasPrecision(Money.Precision, Money.Scale);
            price.Property(money => money.Currency)
                .HasColumnName("currency")
                .HasConversion(currency => currency.Code, code => Currency.Create(code))
                .HasMaxLength(Currency.Length);
        });

        builder.Ignore(item => item.Subtotal);
        builder.HasIndex("OrderId");

        builder.HasOne<Product>()
            .WithMany()
            .HasForeignKey(item => item.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
