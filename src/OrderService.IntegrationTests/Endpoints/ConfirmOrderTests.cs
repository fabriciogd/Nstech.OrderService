using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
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
public sealed class ConfirmOrderTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Customer Ana = Customer.Create(Guid.NewGuid(), "Ana", Email.Create("ana@example.com"), Now);
    private static readonly Customer Bruno = Customer.Create(Guid.NewGuid(), "Bruno", Email.Create("bruno@example.com"), Now);
    private static readonly Product Keyboard = Product.Create(
        Guid.NewGuid(), "KEY", "Keyboard", Money.Create(100m, Currency.Create("BRL")), Now);

    private readonly Order _placed = PlaceOrder(Ana, 3);
    private readonly Order _tooBig = PlaceOrder(Ana, 50);
    private readonly Order _canceled = PlaceOrder(Ana, 1);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        typeof(Order).GetProperty(nameof(Order.Status))!.SetValue(_canceled, OrderStatus.Canceled);

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Customers.AddRange(Ana, Bruno);
        context.Products.Add(Keyboard);
        context.Stocks.Add(Stock.Create(Keyboard.Id, 10, Now));
        context.Orders.AddRange(_placed, _tooBig, _canceled);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Confirm_PlacedOrder_ReturnsOkAndDecreasesStock()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Confirmed", (await response.Content.ReadFromJsonAsync<OrderResponse>())!.Status);
        Assert.Equal(OrderStatus.Confirmed, await StatusAsync(_placed.Id));
        Assert.Equal(7, await StockAsync());
    }

    [Fact]
    public async Task Confirm_Twice_DecreasesStockOnce()
    {
        using var client = CreateCustomerClient(Ana);

        var first = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);
        var second = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal(7, await StockAsync());
    }

    [Fact]
    public async Task Confirm_InsufficientStock_ReturnsConflictAndKeepsOrderPlaced()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.PostAsync($"/v1/orders/{_tooBig.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(OrderStatus.Placed, await StatusAsync(_tooBig.Id));
        Assert.Equal(10, await StockAsync());
    }

    [Fact]
    public async Task Confirm_CanceledOrder_ReturnsConflict()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.PostAsync($"/v1/orders/{_canceled.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(10, await StockAsync());
    }

    [Fact]
    public async Task Confirm_OrderOfAnotherCustomer_ReturnsNotFound()
    {
        using var client = CreateCustomerClient(Bruno);

        var response = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal(OrderStatus.Placed, await StatusAsync(_placed.Id));
    }

    [Fact]
    public async Task Confirm_UnknownOrder_ReturnsNotFound()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.PostAsync($"/v1/orders/{Guid.NewGuid()}/confirm", null);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Confirm_Admin_ConfirmsOrderOfAnyCustomer()
    {
        using var client = CreateClient(User.CreateAdmin(
            Guid.NewGuid(), Username.Create("admin"), PasswordHash.Create("hash"), Now));

        var response = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Confirm_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsync($"/v1/orders/{_placed.Id}/confirm", null);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Order PlaceOrder(Customer customer, int quantity) =>
        Order.Place(
            Guid.NewGuid(),
            customer.Id,
            [new OrderLine(Keyboard.Id, Keyboard.UnitPrice, Quantity.Create(quantity))],
            Guid.NewGuid,
            Now);

    private async Task<OrderStatus> StatusAsync(Guid id)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return (await context.Orders.AsNoTracking().SingleAsync(order => order.Id == id)).Status;
    }

    private async Task<int> StockAsync()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return (await context.Stocks.AsNoTracking().SingleAsync(stock => stock.ProductId == Keyboard.Id)).AvailableQuantity;
    }

    private HttpClient CreateCustomerClient(Customer customer) =>
        CreateClient(User.CreateCustomer(
            Guid.NewGuid(), Username.Create(customer.Name.ToLowerInvariant()), PasswordHash.Create("hash"), customer.Id, Now));

    private HttpClient CreateClient(User user)
    {
        var token = fixture.Factory.Services.GetRequiredService<ITokenService>().Create(user);

        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

        return client;
    }
}
