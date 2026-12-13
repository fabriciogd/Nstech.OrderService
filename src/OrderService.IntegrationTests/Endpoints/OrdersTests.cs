using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Application.Features.V1.Orders;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class OrdersTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private static readonly Customer Ana = Customer.Create(
        Guid.NewGuid(), "Ana", Email.Create("ana@example.com"), DateTimeOffset.UtcNow);
    private static readonly Product Keyboard = CreateProduct("KEY", 349.90m);
    private static readonly Product Mouse = CreateProduct("MOU", 50m);
    private static readonly Product Retired = CreateProduct("OLD", 10m, isActive: false);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Customers.Add(Ana);
        context.Products.AddRange(Keyboard, Mouse, Retired);
        context.Stocks.AddRange(
            Stock.Create(Keyboard.Id, 5, DateTimeOffset.UtcNow),
            Stock.Create(Mouse.Id, 100, DateTimeOffset.UtcNow),
            Stock.Create(Retired.Id, 10, DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Place_ValidOrder_ReturnsCreatedWithLocationAndPersists()
    {
        using var client = CreateClient(Ana.Id);

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            items = new[] { new { productId = Keyboard.Id, quantity = 2 }, new { productId = Mouse.Id, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var order = await response.Content.ReadFromJsonAsync<OrderResponse>();
        Assert.Equal($"/v1/orders/{order!.Id}", response.Headers.Location!.OriginalString);
        Assert.Equal("Placed", order.Status);
        Assert.Equal(749.80m, order.Total);
        Assert.Equal(Ana.Id, order.CustomerId);

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var saved = await context.Orders.Include(o => o.Items).SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Placed, saved.Status);
        Assert.Equal(2, saved.Items.Count);
        // A baixa só acontece na confirmação.
        Assert.Equal(5, (await context.Stocks.SingleAsync(s => s.ProductId == Keyboard.Id)).AvailableQuantity);
    }

    [Fact]
    public async Task Place_Admin_OrdersForInformedCustomer()
    {
        using var client = CreateAdminClient();

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            customerId = Ana.Id,
            items = new[] { new { productId = Mouse.Id, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(Ana.Id, (await response.Content.ReadFromJsonAsync<OrderResponse>())!.CustomerId);
    }

    [Fact]
    public async Task Place_AdminWithoutCustomerId_ReturnsBadRequest()
    {
        using var client = CreateAdminClient();

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            items = new[] { new { productId = Mouse.Id, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("{\"items\":[]}")]
    [InlineData("{\"items\":[{\"quantity\":1}]}")]
    [InlineData("{\"items\":[{\"productId\":\"00000000-0000-0000-0000-0000000000aa\",\"quantity\":0}]}")]
    public async Task Place_InvalidBody_ReturnsBadRequest(string body)
    {
        using var client = CreateClient(Ana.Id);

        var response = await client.PostAsync("/v1/orders", new StringContent(body, System.Text.Encoding.UTF8, "application/json"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.NotNull(await response.Content.ReadFromJsonAsync<ValidationProblemDetails>());
    }

    [Fact]
    public async Task Place_UnknownProduct_ReturnsNotFound()
    {
        using var client = CreateClient(Ana.Id);

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            items = new[] { new { productId = Guid.NewGuid(), quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Place_InactiveProduct_ReturnsConflict()
    {
        using var client = CreateClient(Ana.Id);

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            items = new[] { new { productId = Retired.Id, quantity = 1 } }
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Place_InsufficientStock_ReturnsConflictAndSavesNothing()
    {
        using var client = CreateClient(Ana.Id);

        var response = await client.PostAsJsonAsync("/v1/orders", new
        {
            items = new[] { new { productId = Keyboard.Id, quantity = 6 } }
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        Assert.False(await scope.ServiceProvider.GetRequiredService<AppDbContext>().Orders.AnyAsync());
    }

    [Fact]
    public async Task Place_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync("/v1/orders", new { items = Array.Empty<object>() });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Product CreateProduct(string sku, decimal price, bool isActive = true) =>
        Product.Create(
            Guid.NewGuid(), sku, sku, Money.Create(price, Currency.Create("BRL")), DateTimeOffset.UtcNow, isActive);

    private HttpClient CreateClient(Guid customerId) =>
        CreateClient(User.CreateCustomer(
            Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), customerId, DateTimeOffset.UtcNow));

    private HttpClient CreateAdminClient() =>
        CreateClient(User.CreateAdmin(Guid.NewGuid(), Username.Create("admin"), PasswordHash.Create("hash"), DateTimeOffset.UtcNow));

    private HttpClient CreateClient(User user)
    {
        var token = fixture.Factory.Services.GetRequiredService<ITokenService>().Create(user);

        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

        return client;
    }
}
