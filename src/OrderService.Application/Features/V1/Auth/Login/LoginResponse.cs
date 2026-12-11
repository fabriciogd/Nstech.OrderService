namespace OrderService.Application.Features.V1.Auth.Login;

public sealed record LoginResponse(string AccessToken, string TokenType, DateTimeOffset ExpiresAt);
