using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Orders;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class OrderQueriesTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private static readonly DateTimeOffset Base = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

    private static readonly Customer Ana = Customer.Create(
        Guid.NewGuid(), "Ana", Email.Create("ana@example.com"), Base);
    private static readonly Customer Bruno = Customer.Create(
        Guid.NewGuid(), "Bruno", Email.Create("bruno@example.com"), Base);
    private static readonly Product Keyboard = Product.Create(
        Guid.NewGuid(), "KEY", "Keyboard", Money.Create(349.90m, Currency.Create("BRL")), Base);
    private static readonly Product Mouse = Product.Create(
        Guid.NewGuid(), "MOU", "Mouse", Money.Create(50m, Currency.Create("BRL")), Base);

    // Pedidos de Ana nos dias 1, 2 e 3; um de Bruno no dia 4.
    private readonly Order _anaDay1 = PlaceOrder(Ana, 1, (Keyboard, 2), (Mouse, 1));
    private readonly Order _anaDay2 = PlaceOrder(Ana, 2, (Mouse, 3));
    private readonly Order _anaDay3 = PlaceOrder(Ana, 3, (Keyboard, 1));
    private readonly Order _brunoDay4 = PlaceOrder(Bruno, 4, (Mouse, 1));

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        context.Customers.AddRange(Ana, Bruno);
        context.Products.AddRange(Keyboard, Mouse);
        context.Orders.AddRange(_anaDay1, _anaDay2, _anaDay3, _brunoDay4);
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task GetById_OwnOrder_ReturnsOrderWithItems()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.GetAsync($"/v1/orders/{_anaDay1.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var order = (await response.Content.ReadFromJsonAsync<OrderResponse>())!;
        Assert.Equal(_anaDay1.Id, order.Id);
        Assert.Equal("Placed", order.Status);
        Assert.Equal(749.80m, order.Total);
        Assert.Equal("BRL", order.Currency);
        Assert.Equal(2, order.Items.Count);
        var line = order.Items.Single(item => item.ProductId == Keyboard.Id);
        Assert.Equal(2, line.Quantity);
        Assert.Equal(349.90m, line.UnitPrice);
        Assert.Equal(699.80m, line.Subtotal);
    }

    [Fact]
    public async Task GetById_AnotherCustomersOrder_ReturnsNotFound()
    {
        using var client = CreateCustomerClient(Ana);

        var response = await client.GetAsync($"/v1/orders/{_brunoDay4.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_Admin_ReadsAnyOrder()
    {
        using var client = CreateAdminClient();

        var response = await client.GetAsync($"/v1/orders/{_brunoDay4.Id}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetById_UnknownOrder_ReturnsNotFound()
    {
        using var client = CreateAdminClient();

        var response = await client.GetAsync($"/v1/orders/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task GetById_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync($"/v1/orders/{_anaDay1.Id}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task List_Customer_ReturnsOnlyOwnOrdersNewestFirst()
    {
        using var client = CreateCustomerClient(Ana);

        var page = await ListAsync(client, string.Empty);

        Assert.Equal(3, page.TotalCount);
        Assert.Equal([_anaDay3.Id, _anaDay2.Id, _anaDay1.Id], page.Items.Select(order => order.Id));
        Assert.Equal(2, page.Items[2].ItemCount);
        Assert.Equal(749.80m, page.Items[2].Total);
    }

    [Fact]
    public async Task List_CustomerFilteringForAnotherCustomer_StillSeesOnlyOwnOrders()
    {
        using var client = CreateCustomerClient(Ana);

        var page = await ListAsync(client, $"?customerId={Bruno.Id}");

        Assert.Equal(3, page.TotalCount);
        Assert.All(page.Items, order => Assert.Equal(Ana.Id, order.CustomerId));
    }

    [Fact]
    public async Task List_AdminWithoutFilters_ReturnsAllOrders()
    {
        using var client = CreateAdminClient();

        var page = await ListAsync(client, string.Empty);

        Assert.Equal(4, page.TotalCount);
        Assert.Equal(_brunoDay4.Id, page.Items[0].Id);
    }

    [Fact]
    public async Task List_AdminFilteringByCustomer_ReturnsThatCustomersOrders()
    {
        using var client = CreateAdminClient();

        var page = await ListAsync(client, $"?customerId={Bruno.Id}");

        Assert.Equal([_brunoDay4.Id], page.Items.Select(order => order.Id));
    }

    [Fact]
    public async Task List_FilteringByStatus_ReturnsMatchingOrders()
    {
        using var client = CreateAdminClient();

        Assert.Equal(4, (await ListAsync(client, "?status=Placed")).TotalCount);
        Assert.Equal(0, (await ListAsync(client, "?status=Confirmed")).TotalCount);
    }

    [Fact]
    public async Task List_FilteringByDateRange_IsInclusive()
    {
        using var client = CreateAdminClient();
        var from = Uri.EscapeDataString(Base.AddDays(2).ToString("o"));
        var to = Uri.EscapeDataString(Base.AddDays(3).ToString("o"));

        var page = await ListAsync(client, $"?from={from}&to={to}");

        Assert.Equal([_anaDay3.Id, _anaDay2.Id], page.Items.Select(order => order.Id));
    }

    [Fact]
    public async Task List_Paginates()
    {
        using var client = CreateAdminClient();

        var second = await ListAsync(client, "?page=2&pageSize=3");

        Assert.Equal(4, second.TotalCount);
        Assert.Equal(2, second.TotalPages);
        Assert.Equal([_anaDay1.Id], second.Items.Select(order => order.Id));
    }

    [Theory]
    [InlineData("?page=0")]
    [InlineData("?pageSize=0")]
    [InlineData("?pageSize=101")]
    [InlineData("?status=Unknown")]
    [InlineData("?from=2026-12-03T00:00:00Z&to=2026-12-01T00:00:00Z")]
    public async Task List_InvalidQuery_ReturnsBadRequest(string query)
    {
        using var client = CreateAdminClient();

        var response = await client.GetAsync($"/v1/orders{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/v1/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Order PlaceOrder(Customer customer, int day, params (Product Product, int Quantity)[] lines) =>
        Order.Place(
            Guid.NewGuid(),
            customer.Id,
            lines.Select(line => new OrderLine(line.Product.Id, line.Product.UnitPrice, Quantity.Create(line.Quantity))),
            Guid.NewGuid,
            Base.AddDays(day));

    private static async Task<PagedResponse<OrderSummaryResponse>> ListAsync(HttpClient client, string query)
    {
        var response = await client.GetAsync($"/v1/orders{query}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<PagedResponse<OrderSummaryResponse>>())!;
    }

    private HttpClient CreateCustomerClient(Customer customer) =>
        CreateClient(User.CreateCustomer(
            Guid.NewGuid(), Username.Create("user"), PasswordHash.Create("hash"), customer.Id, DateTimeOffset.UtcNow));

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
