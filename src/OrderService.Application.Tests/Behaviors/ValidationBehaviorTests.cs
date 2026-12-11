using FluentValidation;
using OrderService.Application.Behaviors;
using OrderService.Application.Features.V1.Auth.Login;
using OrderService.Domain.Resources;

namespace OrderService.Application.Tests.Behaviors;

public sealed class ValidationBehaviorTests
{
    private readonly ValidationBehavior<LoginCommand, LoginResponse> _behavior =
        new([new LoginCommandValidator()]);

    [Fact]
    public async Task Handle_InvalidRequest_ThrowsWithoutCallingNext()
    {
        var called = false;

        var exception = await Assert.ThrowsAsync<ValidationException>(() => _behavior.Handle(
            new LoginCommand("", ""),
            () =>
            {
                called = true;
                return Task.FromResult<LoginResponse>(null!);
            },
            CancellationToken.None));

        Assert.False(called);
        Assert.Equal(
            [Message.UsernameRequired, Message.PasswordRequired],
            exception.Errors.Select(error => error.ErrorMessage));
    }

    [Fact]
    public async Task Handle_ValidRequest_CallsNext()
    {
        var token = new LoginResponse("jwt", "Bearer", DateTimeOffset.UnixEpoch);

        var result = await _behavior.Handle(
            new LoginCommand("ana", "Ana@123"),
            () => Task.FromResult(token),
            CancellationToken.None);

        Assert.Same(token, result);
    }
}
