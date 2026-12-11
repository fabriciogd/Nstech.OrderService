using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrderService.Domain.Entities;

namespace OrderService.Infrastructure.Data.Postgres.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.ToTable("customers");
        builder.HasKey(customer => customer.Id);
        builder.Property(customer => customer.Id).ValueGeneratedNever();
        builder.Property(customer => customer.Name).HasMaxLength(Customer.NameMaxLength).IsRequired();
        builder.Property(customer => customer.Email).HasMaxLength(Customer.EmailMaxLength).IsRequired();
        builder.Property(customer => customer.CreatedAt).IsRequired();
        builder.HasIndex(customer => customer.Email).IsUnique();
    }
}
