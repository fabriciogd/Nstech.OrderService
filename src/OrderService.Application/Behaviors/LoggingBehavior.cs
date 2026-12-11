using System.Diagnostics;
using System.Globalization;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using OrderService.Application.Exceptions;
using OrderService.Domain.Common;
using OrderService.Domain.Resources;

namespace OrderService.Application.Behaviors;

/// <summary>Registra início, fim e duração de cada request. O conteúdo do request nunca é registrado.</summary>
public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private const long SlowRequestMilliseconds = 500;

    private static readonly string Handler = $"{typeof(TRequest).Name}Handler";

    // Vem do namespace (Features.V1...); requests sem versão ficam sem a propriedade.
    private static readonly string? ApiVersion = typeof(TRequest).Namespace?
        .Split('.')
        .FirstOrDefault(part => part.Length > 1 && part[0] == 'V' && part[1..].All(char.IsAsciiDigit));

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var properties = new Dictionary<string, object> { ["Handler"] = Handler };

        if (ApiVersion is not null)
        {
            properties["ApiVersion"] = ApiVersion;
        }

        using var scope = logger.BeginScope(properties);

        logger.LogInformation(LogTemplate.StartHandler, Handler);

        var stopwatch = Stopwatch.StartNew();

        try
        {
            var response = await next();
            var elapsed = stopwatch.ElapsedMilliseconds;

            logger.Log(
                elapsed > SlowRequestMilliseconds ? LogLevel.Warning : LogLevel.Information,
                LogTemplate.EndHandler,
                Handler,
                string.Format(CultureInfo.InvariantCulture, Message.RequestCompleted, elapsed));

            return response;
        }
        catch (Exception exception)
        {
            // Erros esperados (entrada, regra de negócio, login, inexistente) são aviso e não levam stack trace.
            if (exception is ValidationException or DomainException or InvalidCredentialsException or NotFoundException)
            {
                logger.LogWarning(LogTemplate.ErrorHandler, Handler, exception.Message);
            }
            else
            {
                logger.LogError(LogTemplate.ErrorHandler, Handler, exception.Message);
            }

            throw;
        }
    }
}
