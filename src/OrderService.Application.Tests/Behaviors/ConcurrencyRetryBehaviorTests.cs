using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using OrderService.Application.Behaviors;
using OrderService.Application.Exceptions;
using OrderService.Application.Features.V1.Orders;
using OrderService.Application.Features.V1.Orders.ConfirmOrder;

namespace OrderService.Application.Tests.Behaviors;

public sealed class ConcurrencyRetryBehaviorTests
{
    private static readonly ConfirmOrderCommand Command = new(Guid.NewGuid());

    private readonly FakeLogger<ConcurrencyRetryBehavior<ConfirmOrderCommand, OrderResponse>> _logger = new();

    [Fact]
    public async Task Handle_NoConflict_CallsNextOnce()
    {
        var calls = 0;

        await HandleAsync(() =>
        {
            calls++;
            return Task.FromResult<OrderResponse>(null!);
        });

        Assert.Equal(1, calls);
        Assert.Empty(_logger.Collector.GetSnapshot());
    }

    [Fact]
    public async Task Handle_ConflictThenSuccess_RetriesAndReturnsResult()
    {
        var calls = 0;
        var expected = (OrderResponse)null!;

        var result = await HandleAsync(() =>
        {
            calls++;
            return calls < 3
                ? Task.FromException<OrderResponse>(new ConcurrencyConflictException())
                : Task.FromResult(expected);
        });

        Assert.Same(expected, result);
        Assert.Equal(3, calls);
        Assert.Equal(2, _logger.Collector.GetSnapshot().Count(record => record.Level == LogLevel.Warning));
    }

    [Fact]
    public async Task Handle_ConflictEveryTime_StopsAfterMaxAttemptsAndThrows()
    {
        var calls = 0;

        await Assert.ThrowsAsync<ConcurrencyConflictException>(() => HandleAsync(() =>
        {
            calls++;
            return Task.FromException<OrderResponse>(new ConcurrencyConflictException());
        }));

        Assert.Equal(ConcurrencyRetryBehavior<ConfirmOrderCommand, OrderResponse>.MaxAttempts, calls);
    }

    [Fact]
    public async Task Handle_OtherException_DoesNotRetry()
    {
        var calls = 0;

        await Assert.ThrowsAsync<InvalidOperationException>(() => HandleAsync(() =>
        {
            calls++;
            return Task.FromException<OrderResponse>(new InvalidOperationException());
        }));

        Assert.Equal(1, calls);
    }

    private Task<OrderResponse> HandleAsync(Func<Task<OrderResponse>> next) =>
        new ConcurrencyRetryBehavior<ConfirmOrderCommand, OrderResponse>(_logger)
            .Handle(Command, () => next(), CancellationToken.None);
}
