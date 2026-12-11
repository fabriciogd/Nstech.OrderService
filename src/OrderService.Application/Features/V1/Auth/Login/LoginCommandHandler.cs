using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Resources;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Features.V1.Auth.Login;

public sealed class LoginCommandHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokenService,
    ILogger<LoginCommandHandler> logger)
    : IRequestHandler<LoginCommand, LoginResponse>
{
    private const string Handler = nameof(LoginCommandHandler);

    public async Task<LoginResponse> Handle(LoginCommand request, CancellationToken cancellationToken)
    {
        var user = await users.GetByUsernameAsync(Username.Create(request.Username), cancellationToken);

        if (user is null || !passwordHasher.Verify(user.PasswordHash.Value, request.Password))
        {
            logger.LogWarning(
                LogTemplate.TraceHandler,
                string.Format(Message.LoginFailed, request.Username),
                Handler,
                nameof(Handle));

            throw new InvalidCredentialsException();
        }

        var token = tokenService.Create(user);

        logger.LogInformation(
            LogTemplate.TraceHandler,
            string.Format(Message.TokenIssued, user.Id),
            Handler,
            nameof(Handle));

        return new LoginResponse(token.Value, "Bearer", token.ExpiresAt);
    }
}
