using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Domain.Resources;
using OrderService.Infrastructure.Security;
using OrderService.IntegrationTests.Fixtures;

namespace OrderService.IntegrationTests.Endpoints;

[Collection(IntegrationCollection.Name)]
[Trait("Category", "Integration")]
public sealed class AuthorizationTests(IntegrationFixture fixture)
{
    [Fact]
    public async Task ProtectedRoute_WithoutToken_ReturnsUnauthorized()
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync(ProtectedProbeController.Route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task ProtectedRoute_ValidToken_ReturnsOk()
    {
        var user = CreateUser();
        using var client = CreateClient(user, TimeProvider.System);

        var response = await client.GetAsync(ProtectedProbeController.Route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(user.Id.ToString(), await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task ProtectedRoute_ExpiredToken_ReturnsUnauthorized()
    {
        // Emitido há um dia, com validade de uma hora.
        using var client = CreateClient(CreateUser(), new FakeTimeProvider(DateTimeOffset.UtcNow.AddDays(-1)));

        var response = await client.GetAsync(ProtectedProbeController.Route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ProtectedRoute_TokenSignedWithAnotherKey_ReturnsUnauthorized()
    {
        using var client = CreateClient(CreateUser(), TimeProvider.System, key: new string('x', 32));

        var response = await client.GetAsync(ProtectedProbeController.Route);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/swagger/v1/swagger.json")]
    public async Task PublicRoute_WithoutToken_ReturnsOk(string route)
    {
        using var client = fixture.Factory.CreateClient();

        var response = await client.GetAsync(route);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Token_AboveRateLimit_ReturnsTooManyRequests()
    {
        // Api própria, para o contador não afetar os demais testes.
        await using var factory = fixture.Factory.WithWebHostBuilder(
            builder => builder.UseSetting("RateLimiting:PermitLimit", "2"));
        using var client = factory.CreateClient();
        var credentials = new { username = "ghost", password = "wrong" };

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var accepted = await client.PostAsJsonAsync("/v1/auth/token", credentials);
            Assert.Equal(HttpStatusCode.Unauthorized, accepted.StatusCode);
        }

        var response = await client.PostAsJsonAsync("/v1/auth/token", credentials);

        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
        Assert.NotNull(response.Headers.RetryAfter);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal(Message.TooManyRequests, problem!.Detail);
    }

    private static User CreateUser() =>
        User.CreateCustomer(Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), Guid.NewGuid(), DateTimeOffset.UtcNow);

    private HttpClient CreateClient(User user, TimeProvider timeProvider, string? key = null)
    {
        var configured = fixture.Factory.Services.GetRequiredService<IOptions<JwtOptions>>().Value;
        var options = Options.Create(new JwtOptions
        {
            Issuer = configured.Issuer,
            Audience = configured.Audience,
            Key = key ?? configured.Key,
            ExpirationMinutes = 60
        });
        var token = new JwtTokenService(options, timeProvider).Create(user);

        var client = fixture.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token.Value);

        return client;
    }
}
