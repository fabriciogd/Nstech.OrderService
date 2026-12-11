using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Entities;
using OrderService.Domain.Resources;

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
        var username = User.NormalizeUsername(request.Username);
        var user = await users.GetByUsernameAsync(username, cancellationToken);

        if (user is null)
        {
            // Gasta o mesmo trabalho de uma verificação, para o tempo de resposta não revelar se o usuário existe.
            passwordHasher.Hash(request.Password);
        }

        if (user is null || !passwordHasher.Verify(user.PasswordHash, request.Password))
        {
            logger.LogWarning(
                LogTemplate.TraceHandler,
                string.Format(Message.LoginFailed, username),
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
