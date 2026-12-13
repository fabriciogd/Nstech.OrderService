using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;

namespace OrderService.Infrastructure.Data.Postgres.Configurations;

internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders", table => table.HasCheckConstraint("ck_orders_total", "total >= 0"));
        builder.HasKey(order => order.Id);
        builder.Property(order => order.Id).ValueGeneratedNever();
        builder.Property(order => order.Status).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.ComplexProperty(order => order.Total, total =>
        {
            total.Property(money => money.Amount)
                .HasColumnName("total")
                .HasPrecision(Money.Precision, Money.Scale);
            total.Property(money => money.Currency)
                .HasColumnName("currency")
                .HasConversion(currency => currency.Code, code => Currency.Create(code))
                .HasMaxLength(Currency.Length);
        });
        builder.Property(order => order.CreatedAt).IsRequired();

        // Índices das listagens: filtro por cliente ou estado, sempre ordenado pela data mais recente.
        builder.HasIndex(order => new { order.CustomerId, order.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_orders_customer_id_created_at");
        builder.HasIndex(order => new { order.Status, order.CreatedAt })
            .IsDescending(false, true)
            .HasDatabaseName("ix_orders_status_created_at");

        // Token de concorrência otimista (xmin), usado pela confirmação e cancelamento.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(order => order.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(order => order.Items)
            .WithOne()
            .HasForeignKey("OrderId")
            .OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(order => order.Items).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
