using Serilog;
using Serilog.Events;

namespace OrderService.Api.Logging;

public static class LoggingExtensions
{
    public static IApplicationBuilder UseRequestLogging(this IApplicationBuilder app) =>
        app.UseSerilogRequestLogging(options => options.GetLevel = GetRequestLevel);

    // Health checks bem-sucedidos são frequentes e não informam nada: ficam em Verbose.
    private static LogEventLevel GetRequestLevel(HttpContext context, double elapsedMs, Exception? exception)
    {
        if (exception is not null || context.Response.StatusCode >= StatusCodes.Status500InternalServerError)
        {
            return LogEventLevel.Error;
        }

        return context.Request.Path.StartsWithSegments("/health")
            ? LogEventLevel.Verbose
            : LogEventLevel.Information;
    }
}
