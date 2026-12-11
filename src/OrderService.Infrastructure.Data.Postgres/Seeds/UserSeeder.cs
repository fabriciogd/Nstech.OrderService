using Microsoft.EntityFrameworkCore;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;

namespace OrderService.Infrastructure.Data.Postgres.Seeds;

/// <summary>Usuários de demonstração; as senhas estão no README e valem apenas para desenvolvimento.</summary>
internal sealed class UserSeeder(IPasswordHasher passwordHasher, TimeProvider timeProvider) : ISeeder
{
    public int Order => 2;

    public async Task SeedAsync(AppDbContext context, CancellationToken cancellationToken)
    {
        var existing = await context.Users
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        var now = timeProvider.GetUtcNow();

        if (!existing.Contains(SeedIds.Users.Admin))
        {
            context.Users.Add(User.CreateAdmin(
                SeedIds.Users.Admin,
                Username.Create("admin"),
                PasswordHash.Create(passwordHasher.Hash("Admin@123")),
                now));
        }

        AddCustomer(SeedIds.Users.Ana, "ana", "Ana@123", SeedIds.Customers.Ana);
        AddCustomer(SeedIds.Users.Bruno, "bruno", "Bruno@123", SeedIds.Customers.Bruno);
        AddCustomer(SeedIds.Users.Carla, "carla", "Carla@123", SeedIds.Customers.Carla);

        void AddCustomer(Guid id, string username, string password, Guid customerId)
        {
            if (!existing.Contains(id))
            {
                context.Users.Add(User.CreateCustomer(
                    id,
                    Username.Create(username),
                    PasswordHash.Create(passwordHasher.Hash(password)),
                    customerId,
                    now));
            }
        }
    }
}
