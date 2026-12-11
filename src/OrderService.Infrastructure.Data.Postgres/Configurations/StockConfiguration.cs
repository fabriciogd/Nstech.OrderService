using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Data.Postgres.Configurations;

internal sealed class StockConfiguration : IEntityTypeConfiguration<Stock>
{
    public void Configure(EntityTypeBuilder<Stock> builder)
    {
        // Última barreira: o domínio já recusa saldo negativo, o banco garante mesmo para escritas fora dele.
        builder.ToTable("stocks", table => table.HasCheckConstraint("ck_stocks_available_quantity", "available_quantity >= 0"));
        builder.HasKey(stock => stock.ProductId);
        builder.Property(stock => stock.ProductId).ValueGeneratedNever();
        builder.Property(stock => stock.AvailableQuantity).IsRequired();
        builder.Property(stock => stock.UpdatedAt).IsRequired();

        // Token de concorrência otimista: o Npgsql mapeia uint como a coluna de sistema xmin, sem coluna extra.
        builder.Property<uint>("xmin").IsRowVersion();

        builder.HasOne<Product>()
            .WithOne()
            .HasForeignKey<Stock>(stock => stock.ProductId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
