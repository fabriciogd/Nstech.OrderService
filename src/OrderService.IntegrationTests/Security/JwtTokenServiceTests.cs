using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using Microsoft.IdentityModel.JsonWebTokens;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;
using OrderService.Infrastructure.Security;

namespace OrderService.IntegrationTests.Security;

// Sem o trait de integração: não precisa de Docker.
public sealed class JwtTokenServiceTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Create_CustomerUser_IssuesClaimsAndExpiration()
    {
        var customerId = Guid.NewGuid();
        var user = User.CreateCustomer(Guid.NewGuid(), Username.Create("ana"), PasswordHash.Create("hash"), customerId, Now);
        var options = Options.Create(new JwtOptions
        {
            Issuer = "issuer",
            Audience = "audience",
            Key = new string('k', 32),
            ExpirationMinutes = 30
        });

        var token = new JwtTokenService(options, new FakeTimeProvider(Now)).Create(user);

        var jwt = new JsonWebToken(token.Value);
        Assert.Equal(user.Id.ToString(), jwt.Subject);
        Assert.Equal("Customer", jwt.GetClaim(JwtTokenService.RoleClaim).Value);
        Assert.Equal(customerId.ToString(), jwt.GetClaim(JwtTokenService.CustomerIdClaim).Value);
        Assert.Equal("issuer", jwt.Issuer);
        Assert.Equal(Now.AddMinutes(30), token.ExpiresAt);
        Assert.Equal(Now.AddMinutes(30).UtcDateTime, jwt.ValidTo);
    }
}
