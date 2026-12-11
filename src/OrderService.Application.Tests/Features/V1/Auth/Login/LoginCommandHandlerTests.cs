using Microsoft.Extensions.Logging.Testing;
using NSubstitute;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Auth.Login;
using OrderService.Domain.Entities;
using OrderService.Domain.ValueObjects;

namespace OrderService.Application.Tests.Features.V1.Auth.Login;

public sealed class LoginCommandHandlerTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 12, 0, 0, TimeSpan.Zero);

    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IPasswordHasher _hasher = Substitute.For<IPasswordHasher>();
    private readonly ITokenService _tokens = Substitute.For<ITokenService>();
    private readonly FakeLogger<LoginCommandHandler> _logger = new();
    private readonly User _admin = User.CreateAdmin(
        Guid.NewGuid(), Username.Create("admin"), PasswordHash.Create("stored-hash"), Now);

    [Fact]
    public async Task Handle_ValidCredentials_ReturnsToken()
    {
        _users.GetByUsernameAsync(Username.Create("admin"), Arg.Any<CancellationToken>()).Returns(_admin);
        _hasher.Verify("stored-hash", "secret").Returns(true);
        _tokens.Create(_admin).Returns(new AccessToken("jwt", Now.AddHours(1)));

        var token = await HandleAsync("admin", "secret");

        Assert.Equal(new LoginResponse("jwt", "Bearer", Now.AddHours(1)), token);
    }

    [Fact]
    public async Task Handle_UnknownUser_Throws()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(() => HandleAsync("ghost", "secret"));

        _tokens.DidNotReceiveWithAnyArgs().Create(default!);
    }

    [Fact]
    public async Task Handle_WrongPassword_ThrowsWithoutLoggingPassword()
    {
        _users.GetByUsernameAsync(Username.Create("admin"), Arg.Any<CancellationToken>()).Returns(_admin);

        await Assert.ThrowsAsync<InvalidCredentialsException>(() => HandleAsync("admin", "wrong-secret"));

        _tokens.DidNotReceiveWithAnyArgs().Create(default!);
        Assert.DoesNotContain(
            _logger.Collector.GetSnapshot(),
            record => record.Message.Contains("wrong-secret", StringComparison.Ordinal));
    }

    private Task<LoginResponse> HandleAsync(string username, string password) =>
        new LoginCommandHandler(_users, _hasher, _tokens, _logger)
            .Handle(new LoginCommand(username, password), CancellationToken.None);
}
