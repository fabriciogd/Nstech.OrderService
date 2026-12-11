using System.Globalization;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Abstractions;
using OrderService.Domain.Resources;

namespace OrderService.Application.Behaviors;

/// <summary>
/// Responde do cache as queries <see cref="ICacheableQuery"/>. O cache é opcional:
/// quando ele falha, o handler é executado e o request segue normalmente.
/// </summary>
public sealed class CachingBehavior<TRequest, TResponse>(
    ICacheService cache,
    ILogger<CachingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : ICacheableQuery
    where TResponse : class
{
    private static readonly string Handler = $"{typeof(TRequest).Name}Handler";

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var key = request.CacheKey;

        try
        {
            var cached = await cache.GetAsync<TResponse>(key, cancellationToken);

            if (cached is not null)
            {
                logger.LogInformation(LogTemplate.TraceHandler, string.Format(CultureInfo.InvariantCulture, Message.CacheHit, key), Handler, nameof(Handle));
                return cached;
            }
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, LogTemplate.TraceHandler, string.Format(CultureInfo.InvariantCulture, Message.CacheReadFailed, key), Handler, nameof(Handle));
        }

        var response = await next();

        try
        {
            await cache.SetAsync(key, response, request.Ttl, cancellationToken);
            logger.LogInformation(LogTemplate.TraceHandler, string.Format(CultureInfo.InvariantCulture, Message.CacheStored, key), Handler, nameof(Handle));
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, LogTemplate.TraceHandler, string.Format(CultureInfo.InvariantCulture, Message.CacheWriteFailed, key), Handler, nameof(Handle));
        }

        return response;
    }
}
