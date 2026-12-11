using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.Infrastructure.Data.Postgres.Seeds;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Persistence;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class DatabaseTests(IntegrationFixture fixture) : IAsyncLifetime
{
    public Task InitializeAsync() => fixture.ResetDatabaseAsync();

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Startup_AppliesAllMigrations()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Assert.NotEmpty(await context.Database.GetAppliedMigrationsAsync());
        Assert.Empty(await context.Database.GetPendingMigrationsAsync());
    }

    [Fact]
    public async Task Seed_RunTwice_DoesNotDuplicate()
    {
        await SeedAsync();
        await SeedAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var ids = await context.Customers.Select(customer => customer.Id).ToListAsync();

        Assert.Equal(
            [SeedIds.Customers.Ana, SeedIds.Customers.Bruno, SeedIds.Customers.Carla],
            ids.Order());
    }

    [Fact]
    public async Task Health_WithDatabase_ReturnsOk()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Seed_Users_StoresHashedPasswordsWithoutDuplicating()
    {
        await SeedAsync();
        await SeedAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        var users = await context.Users.ToDictionaryAsync(user => user.Username.Value);

        Assert.Equal(["admin", "ana", "bruno", "carla"], users.Keys.Order());
        Assert.Equal(UserRole.Admin, users["admin"].Role);
        Assert.Equal(SeedIds.Customers.Ana, users["ana"].CustomerId);
        Assert.True(hasher.Verify(users["admin"].PasswordHash.Value, "Admin@123"));
        Assert.True(hasher.Verify(users["ana"].PasswordHash.Value, "Ana@123"));
    }

    private async Task SeedAsync()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}
