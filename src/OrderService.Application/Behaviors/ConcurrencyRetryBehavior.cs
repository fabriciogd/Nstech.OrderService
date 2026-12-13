using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Application.Exceptions;
using OrderService.Domain.Resources;

namespace OrderService.Application.Behaviors;

/// <summary>
/// Reexecuta o command quando a gravação perde a disputa por <see cref="ConcurrencyConflictException"/>.
/// Cada tentativa recomeça do handler, que recarrega o estado atual (o <c>UnitOfWork</c> descarta o que estava rastreado).
/// Esgotadas as tentativas, a exceção segue e vira 409.
/// </summary>
public sealed class ConcurrencyRetryBehavior<TRequest, TResponse>(
    ILogger<ConcurrencyRetryBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRetryOnConcurrencyConflict
{
    public const int MaxAttempts = 3;

    private static readonly string Handler = $"{typeof(TRequest).Name}Handler";

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                return await next();
            }
            catch (ConcurrencyConflictException) when (attempt < MaxAttempts)
            {
                logger.LogWarning(
                    LogTemplate.TraceHandler,
                    string.Format(Message.ConcurrencyRetry, attempt, MaxAttempts),
                    Handler,
                    nameof(Handle));
            }
        }
    }
}
