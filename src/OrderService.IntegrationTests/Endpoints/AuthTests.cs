using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using OrderService.Application.Features.V1.Auth.Login;
using OrderService.Domain.Resources;
using OrderService.Infrastructure.Data.Postgres.Seeds;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AuthTests(IntegrationFixture fixture) : IAsyncLifetime
{
    private const string Route = "/v1/auth/token";

    public async Task InitializeAsync()
    {
        await fixture.ResetDatabaseAsync();

        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Token_ValidCredentials_ReturnsToken()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Route, new { username = "ana", password = "Ana@123" });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(["1.0"], response.Headers.GetValues("api-supported-versions"));
        var token = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.Equal("Bearer", token!.TokenType);
        Assert.NotEmpty(token.AccessToken);
    }

    [Theory]
    [InlineData("ana", "wrong")]
    [InlineData("ghost", "Ana@123")]
    [InlineData("Ana", "Ana@123")]
    public async Task Token_InvalidCredentials_ReturnsUnauthorized(string username, string password)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Route, new { username, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(Message.InvalidCredentials, problem!.Detail);
    }

    [Fact]
    public async Task Token_MissingFields_ReturnsBadRequestWithErrors()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(Route, new { });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.Equal([Message.UsernameRequired], problem!.Errors["username"]);
        Assert.Equal([Message.PasswordRequired], problem.Errors["password"]);
    }

    [Theory]
    [InlineData("")]
    [InlineData("{ invalid")]
    public async Task Token_UnreadableBody_ReturnsBadRequest(string body)
    {
        using var client = fixture.Factory.CreateClient();
        using var content = new StringContent(body, Encoding.UTF8, "application/json");

        var response = await client.PostAsync(Route, content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task Token_UnknownVersion_ReturnsNotFound()
    {
        using var client = fixture.Factory.CreateClient();

        var credentials = new { username = "ana", password = "Ana@123" };
        var login = await client.PostAsJsonAsync(Route, credentials);
        var token = await login.Content.ReadFromJsonAsync<LoginResponse>();
        // Sem token, a fallback policy responderia 401 antes de revelar que a rota não existe.
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token!.AccessToken);

        var response = await client.PostAsJsonAsync("/v2/auth/token", credentials);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Swagger_DocumentsVersionedRoute()
    {
        using var client = fixture.Factory.CreateClient();

        var document = await client.GetStringAsync("/swagger/v1/swagger.json");

        Assert.Contains(Route, document, StringComparison.Ordinal);
    }
}
