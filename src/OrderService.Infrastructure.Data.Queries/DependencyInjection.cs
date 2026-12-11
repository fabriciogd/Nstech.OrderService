using Microsoft.Extensions.DependencyInjection;

namespace OrderService.Infrastructure.Data.Queries;

public static class DependencyInjection
{
    /// <summary>Registra os handlers de query; os behaviors são os registrados pela Application.</summary>
    public static IServiceCollection AddQueries(this IServiceCollection services) =>
        services.AddMediatR(configuration =>
            configuration.RegisterServicesFromAssembly(typeof(DependencyInjection).Assembly));
}
