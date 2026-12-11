using OrderService.Domain.Entities;

namespace OrderService.Application.Abstractions;

public interface ITokenService
{
    AccessToken Create(User user);
}

public sealed record AccessToken(string Value, DateTimeOffset ExpiresAt);
