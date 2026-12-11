using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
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

    [Fact]
    public async Task Seed_Products_PersistsCatalogWithoutDuplicating()
    {
        await SeedAsync();
        await SeedAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var products = await context.Products.ToDictionaryAsync(product => product.Id);

        Assert.Equal(10, products.Count);
        Assert.Equal(4299.90m, products[SeedIds.Products.Notebook].UnitPrice.Amount);
        Assert.Equal("BRL", products[SeedIds.Products.Notebook].UnitPrice.Currency.Code);
        Assert.False(products[SeedIds.Products.Printer].IsActive);
    }

    [Fact]
    public async Task Seed_Stocks_OneRowPerProductWithoutDuplicating()
    {
        await SeedAsync();
        await SeedAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var stocks = await context.Stocks.ToDictionaryAsync(stock => stock.ProductId);
        var productIds = await context.Products.Select(product => product.Id).ToListAsync();

        Assert.Equal(productIds.Order(), stocks.Keys.Order());
        Assert.Equal(0, stocks[SeedIds.Products.Webcam].AvailableQuantity);
        Assert.Equal(3, stocks[SeedIds.Products.Notebook].AvailableQuantity);
    }

    [Fact]
    public async Task Stock_NegativeQuantityInDatabase_IsRejectedByCheckConstraint()
    {
        await SeedAsync();
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var exception = await Assert.ThrowsAsync<PostgresException>(() => context.Database.ExecuteSqlRawAsync(
            "UPDATE stocks SET available_quantity = -1 WHERE product_id = {0}",
            SeedIds.Products.Mouse));

        Assert.Equal(PostgresErrorCodes.CheckViolation, exception.SqlState);
    }

    [Fact]
    public async Task Stock_ConcurrentUpdates_SecondWriterFailsOnXmin()
    {
        await SeedAsync();
        await using var firstScope = fixture.Factory.Services.CreateAsyncScope();
        await using var secondScope = fixture.Factory.Services.CreateAsyncScope();
        var first = firstScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var second = secondScope.ServiceProvider.GetRequiredService<AppDbContext>();
        var now = DateTimeOffset.UtcNow;

        var firstStock = await first.Stocks.SingleAsync(stock => stock.ProductId == SeedIds.Products.Mouse);
        var secondStock = await second.Stocks.SingleAsync(stock => stock.ProductId == SeedIds.Products.Mouse);
        firstStock.Decrease(10, now);
        secondStock.Decrease(10, now);

        await first.SaveChangesAsync();

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    private async Task SeedAsync()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();

        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }
}
