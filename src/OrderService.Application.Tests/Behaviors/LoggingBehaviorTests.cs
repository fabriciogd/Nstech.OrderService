using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using OrderService.Application.Behaviors;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Auth.Login;

namespace OrderService.Application.Tests.Behaviors;

public sealed class LoggingBehaviorTests
{
    private static readonly LoginCommand Command = new("ana", "super-secret");
    private static readonly LoginResponse Token = new("jwt", "Bearer", DateTimeOffset.UnixEpoch);

    private readonly FakeLogger<LoggingBehavior<LoginCommand, LoginResponse>> _logger = new();

    [Fact]
    public async Task Handle_Success_LogsStartAndEndWithoutPassword()
    {
        await HandleAsync(() => Task.FromResult(Token));

        var records = _logger.Collector.GetSnapshot();
        Assert.Equal(2, records.Count);
        Assert.StartsWith("[Iniciando] handler: LoginCommandHandler", records[0].Message, StringComparison.Ordinal);
        Assert.StartsWith("[Finalizando] handler: LoginCommandHandler", records[1].Message, StringComparison.Ordinal);
        Assert.DoesNotContain(records, record => record.Message.Contains("super-secret", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Handle_ExpectedError_LogsWarningAndRethrows()
    {
        await Assert.ThrowsAsync<InvalidCredentialsException>(
            () => HandleAsync(() => throw new InvalidCredentialsException()));

        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    [Fact]
    public async Task Handle_UnexpectedError_LogsError()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => HandleAsync(() => throw new InvalidOperationException("boom")));

        Assert.Equal(LogLevel.Error, _logger.LatestRecord.Level);
    }

    [Fact]
    public void Command_ToString_DoesNotExposePassword()
    {
        Assert.DoesNotContain("super-secret", Command.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Handle_NotFound_LogsWarning()
    {
        await Assert.ThrowsAsync<NotFoundException>(
            () => HandleAsync(() => throw new NotFoundException("missing")));

        Assert.Equal(LogLevel.Warning, _logger.LatestRecord.Level);
    }

    private Task<LoginResponse> HandleAsync(RequestHandlerDelegate<LoginResponse> next) =>
        new LoggingBehavior<LoginCommand, LoginResponse>(_logger).Handle(Command, next, CancellationToken.None);
}
