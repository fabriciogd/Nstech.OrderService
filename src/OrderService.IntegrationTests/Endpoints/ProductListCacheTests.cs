using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.IntegrationTests.Fixtures;
using StackExchange.Redis;
using Testcontainers.Redis;

namespace OrderService.IntegrationTests.Endpoints;

/// <summary>Cada teste usa uma Api própria, para começar com o cache vazio.</summary>
[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProductListCacheTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private const string Key = "OrderService:v1:products:list:p1:s20";

    private readonly Guid _productId = Guid.NewGuid();

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Products.Add(Product.Create(
            _productId,
            "KEY",
            "Keyboard",
            Money.Create(349.90m, Currency.Create("BRL")),
            DateTimeOffset.UtcNow,
            isActive: true));
        context.Stocks.Add(Stock.Create(_productId, 10, DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task List_MemoryCache_ServesSecondRequestFromCache()
    {
        await using var factory = CreateFactory(string.Empty);
        using var client = CreateClient(factory);

        await ListAsync(client);
        await RenameProductAsync("Mouse");

        Assert.Equal("Keyboard", Assert.Single((await ListAsync(client)).Items).Name);
    }

    [Fact]
    public async Task List_CachedPage_ShowsCurrentStock()
    {
        await using var factory = CreateFactory(string.Empty);
        using var client = CreateClient(factory);

        Assert.Equal(10, Assert.Single((await ListAsync(client)).Items).AvailableQuantity);
        await RenameProductAsync("Mouse");
        await ChangeStockAsync(3);

        var item = Assert.Single((await ListAsync(client)).Items);

        // O nome vem do cache; a quantidade, do banco.
        Assert.Equal("Keyboard", item.Name);
        Assert.Equal(3, item.AvailableQuantity);
    }

    [Fact]
    public async Task GetById_AfterStockChange_ShowsCurrentStock()
    {
        await using var factory = CreateFactory(string.Empty);
        using var client = CreateClient(factory);

        await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{_productId}");
        await ChangeStockAsync(4);

        var product = await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{_productId}");

        Assert.Equal(4, product!.AvailableQuantity);
    }

    [Fact]
    public async Task GetById_AfterChange_ReadsFromDatabase()
    {
        await using var factory = CreateFactory(string.Empty);
        using var client = CreateClient(factory);

        await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{_productId}");
        await RenameProductAsync("Mouse");

        var product = await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{_productId}");

        Assert.Equal("Mouse", product!.Name);
    }

    [Fact]
    public async Task List_Redis_StoresOnlyTheListingAndServesFromIt()
    {
        await using var redis = new RedisBuilder().WithImage("redis:7-alpine").Build();
        await redis.StartAsync();
        await using var factory = CreateFactory(redis.GetConnectionString());
        using var client = CreateClient(factory);
        await using var connection = await ConnectionMultiplexer.ConnectAsync(
            $"{redis.GetConnectionString()},allowAdmin=true");
        var server = connection.GetServer(connection.GetEndPoints()[0]);

        await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{_productId}");
        Assert.Empty(server.Keys());

        var first = await ListAsync(client);
        await RenameProductAsync("Mouse");
        var second = await ListAsync(client);

        Assert.Equal(Key, (string?)Assert.Single(server.Keys()));
        var ttl = await connection.GetDatabase().KeyTimeToLiveAsync(Key);
        Assert.InRange(ttl!.Value, TimeSpan.FromMinutes(9), TimeSpan.FromMinutes(10));
        Assert.Equal(first.Items, second.Items);
        Assert.Equal(first.TotalCount, second.TotalCount);
    }

    [Fact]
    public async Task List_RedisUnavailable_AnswersFromDatabaseAndReportsDegraded()
    {
        await using var factory = CreateFactory("localhost:1");
        using var client = CreateClient(factory);

        var page = await ListAsync(client);
        var health = await client.GetAsync("/health");

        Assert.Equal("Keyboard", Assert.Single(page.Items).Name);
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        Assert.Equal("Degraded", await health.Content.ReadAsStringAsync());
    }

    private static async Task<PagedResponse<ProductResponse>> ListAsync(HttpClient client) =>
        (await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/v1/products"))!;

    private WebApplicationFactory<Program> CreateFactory(string redisConnectionString) =>
        fixture.Factory.WithWebHostBuilder(builder =>
            builder.UseSetting("Cache:ConnectionString", redisConnectionString));

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory)
    {
        var user = User.CreateCustomer(
            Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), Guid.NewGuid(), DateTimeOffset.UtcNow);
        var client = factory.CreateClient();
        var token = factory.Services.GetRequiredService<ITokenService>().Create(user);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

        return client;
    }

    private async Task ChangeStockAsync(int quantity)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Ainda não há caso de uso que mexa no estoque: a mudança vai direto ao banco.
        await context.Database.ExecuteSqlAsync(
            $"UPDATE stocks SET available_quantity = {quantity} WHERE product_id = {_productId}");
    }

    private async Task RenameProductAsync(string name)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Não há caso de uso de escrita do catálogo: a mudança vai direto ao banco.
        await context.Database.ExecuteSqlAsync($"UPDATE products SET name = {name} WHERE id = {_productId}");
    }
}
