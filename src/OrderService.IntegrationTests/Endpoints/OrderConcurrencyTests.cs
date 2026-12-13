using System.Net;
using System.Net.Http.Headers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Domain.Entities;
using OrderService.Domain.Enums;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class OrderConcurrencyTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private const int Contenders = 8;
    private const int InitialStock = 5;

    private static readonly DateTimeOffset Now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Customer Ana = Customer.Create(Guid.NewGuid(), "Ana", Email.Create("ana@example.com"), Now);
    private static readonly Product Keyboard = Product.Create(
        Guid.NewGuid(), "KEY", "Keyboard", Money.Create(100m, Currency.Create("BRL")), Now);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Customers.Add(Ana);
        context.Products.Add(Keyboard);
        context.Stocks.Add(Stock.Create(Keyboard.Id, InitialStock, Now));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Confirm_SameOrderSimultaneously_DecreasesStockOnce()
    {
        var order = await SeedOrdersAsync(1, quantity: 2);

        var statuses = await ConfirmAllAsync(Enumerable.Repeat(order[0], Contenders));

        // Quem perde a disputa recarrega, encontra o pedido já confirmado e responde como no-op.
        Assert.All(statuses, status => Assert.Equal(HttpStatusCode.OK, status));
        Assert.Equal(InitialStock - 2, await StockAsync());
    }

    [Fact]
    public async Task Confirm_ManyOrdersForSameProduct_NeverOversellsOrDecreasesTwice()
    {
        // 8 pedidos de 1 unidade disputam 5 unidades.
        var orders = await SeedOrdersAsync(Contenders, quantity: 1);

        var statuses = await ConfirmAllAsync(orders);

        var succeeded = statuses.Count(status => status == HttpStatusCode.OK);
        Assert.All(statuses, status => Assert.True(
            status is HttpStatusCode.OK or HttpStatusCode.Conflict, $"Status inesperado: {status}."));
        Assert.InRange(succeeded, 1, InitialStock);

        // O saldo bate com os pedidos confirmados: nada negativo e nenhuma baixa perdida ou em dobro.
        Assert.Equal(succeeded, await ConfirmedOrdersAsync());
        Assert.Equal(InitialStock - succeeded, await StockAsync());
    }

    private async Task<Guid[]> SeedOrdersAsync(int count, int quantity)
    {
        var orders = Enumerable.Range(0, count)
            .Select(_ => Order.Place(
                Guid.NewGuid(),
                Ana.Id,
                [new OrderLine(Keyboard.Id, Keyboard.UnitPrice, Quantity.Create(quantity))],
                Guid.NewGuid,
                Now))
            .ToArray();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Orders.AddRange(orders);
        await context.SaveChangesAsync();

        return orders.Select(order => order.Id).ToArray();
    }

    private async Task<HttpStatusCode[]> ConfirmAllAsync(IEnumerable<Guid> orderIds)
    {
        var user = User.CreateCustomer(
            Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), Ana.Id, Now);
        var token = fixture.Factory.Services.GetRequiredService<ITokenService>().Create(user);

        var tasks = orderIds.Select(async id =>
        {
            using var client = fixture.Factory.CreateClient();
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

            var response = await client.PostAsync($"/v1/orders/{id}/confirm", null);

            return response.StatusCode;
        }).ToArray();

        return await Task.WhenAll(tasks);
    }

    private async Task<int> StockAsync()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return (await context.Stocks.AsNoTracking().SingleAsync(stock => stock.ProductId == Keyboard.Id)).AvailableQuantity;
    }

    private async Task<int> ConfirmedOrdersAsync()
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        return await context.Orders.CountAsync(order => order.Status == OrderStatus.Confirmed);
    }
}
