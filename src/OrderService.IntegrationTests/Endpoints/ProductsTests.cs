using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Abstractions;
using OrderService.Application.Features.V1;
using OrderService.Application.Features.V1.Products;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Data.Postgres.Context;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class ProductsTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private static readonly Product Keyboard = CreateProduct("KEY", "Keyboard", 349.90m);
    private static readonly Product Monitor = CreateProduct("MON", "Monitor", 1599.00m);
    private static readonly Product Printer = CreateProduct("PRI", "Printer", 999.00m, isActive: false);

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        // Fora da ordem alfabética, para a ordenação ser verificada.
        context.Products.AddRange(Printer, Keyboard, Monitor);
        // O monitor fica sem linha de estoque: conta como zero.
        context.Stocks.AddRange(
            Stock.Create(Keyboard.Id, 60, DateTimeOffset.UtcNow),
            Stock.Create(Printer.Id, 0, DateTimeOffset.UtcNow));
        await context.SaveChangesAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task List_WithoutParameters_ReturnsFirstPageOrderedByName()
    {
        using var client = CreateClient();

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/v1/products");

        Assert.Equal(1, page!.Page);
        Assert.Equal(20, page.PageSize);
        Assert.Equal(3, page.TotalCount);
        Assert.Equal(1, page.TotalPages);
        Assert.Equal(["Keyboard", "Monitor", "Printer"], page.Items.Select(product => product.Name));
        Assert.False(page.Items[2].IsActive);
        Assert.Equal([60, 0, 0], page.Items.Select(product => product.AvailableQuantity));
    }

    [Fact]
    public async Task List_SecondPage_ReturnsRemainingItems()
    {
        using var client = CreateClient();

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>("/v1/products?page=2&pageSize=2");

        Assert.Equal(2, page!.TotalPages);
        Assert.Equal(Printer.Id, Assert.Single(page.Items).Id);
    }

    [Theory]
    [InlineData("page=3&pageSize=2")]
    [InlineData("page=21474836&pageSize=100")]
    public async Task List_PageBeyondTheEnd_ReturnsEmptyItems(string query)
    {
        using var client = CreateClient();

        var page = await client.GetFromJsonAsync<PagedResponse<ProductResponse>>($"/v1/products?{query}");

        Assert.Empty(page!.Items);
        Assert.Equal(3, page.TotalCount);
    }

    [Theory]
    [InlineData("page=0", "page")]
    [InlineData("page=21474837", "page")]
    [InlineData("pageSize=0", "pageSize")]
    [InlineData("pageSize=101", "pageSize")]
    public async Task List_InvalidPagination_ReturnsBadRequest(string query, string field)
    {
        using var client = CreateClient();

        var response = await client.GetAsync($"/v1/products?{query}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Contains(field, problem!.Errors.Keys);
    }

    [Fact]
    public async Task GetById_ExistingProduct_ReturnsProduct()
    {
        using var client = CreateClient();

        var product = await client.GetFromJsonAsync<ProductResponse>($"/v1/products/{Keyboard.Id}");

        Assert.Equal(new ProductResponse(Keyboard.Id, "KEY", "Keyboard", 349.90m, "BRL", true, 60), product);
    }

    [Fact]
    public async Task GetById_UnknownProduct_ReturnsNotFound()
    {
        using var client = CreateClient();
        var id = Guid.NewGuid();

        var response = await client.GetAsync($"/v1/products/{id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(string.Format(Message.ProductNotFound, id), problem!.Detail);
    }

    [Fact]
    public async Task List_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync("/v1/products");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static Product CreateProduct(string sku, string name, decimal price, bool isActive = true) =>
        Product.Create(
            Guid.NewGuid(),
            sku,
            name,
            Money.Create(price, Currency.Create("BRL")),
            DateTimeOffset.UtcNow,
            isActive);

    private HttpClient CreateClient()
    {
        var user = User.CreateCustomer(
            Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), Guid.NewGuid(), DateTimeOffset.UtcNow);
        var token = fixture.Factory.Services.GetRequiredService<ITokenService>().Create(user);

        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

        return client;
    }
}
