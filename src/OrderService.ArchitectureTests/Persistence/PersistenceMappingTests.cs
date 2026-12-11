using Microsoft.EntityFrameworkCore;
using OrderService.Domain.Common;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.ArchitectureTests.Persistence;

public class PersistenceMappingTests
{
    [Fact]
    public void Entities_HaveEntityTypeConfiguration()
    {
        var configured = typeof(AppDbContext).Assembly.GetTypes()
            .Where(type => type.Namespace == "OrderService.Infrastructure.Data.Postgres.Configurations")
            .SelectMany(type => type.GetInterfaces())
            .Where(contract => contract.IsGenericType
                && contract.GetGenericTypeDefinition() == typeof(IEntityTypeConfiguration<>))
            .Select(contract => contract.GetGenericArguments()[0])
            .ToHashSet();

        var missing = typeof(IEntity).Assembly.GetTypes()
            .Where(type => type is { IsClass: true, IsAbstract: false } && type.IsAssignableTo(typeof(IEntity)))
            .Where(type => !configured.Contains(type));

        Assert.Empty(missing);
    }
}
