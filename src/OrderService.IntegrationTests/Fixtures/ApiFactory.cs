using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace OrderService.IntegrationTests.Fixtures;

public sealed class ApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Os testes não enviam logs a um Seq real: o sink (segundo item de WriteTo) aponta para uma porta sem serviço.
        builder.UseSetting("Serilog:WriteTo:1:Args:serverUrl", "http://localhost:1");

        var postgres = new NpgsqlConnectionStringBuilder(connectionString);
        builder.UseSetting("Postgres:Host", postgres.Host);
        builder.UseSetting("Postgres:Port", postgres.Port.ToString());
        builder.UseSetting("Postgres:Database", postgres.Database);
        builder.UseSetting("Postgres:User", postgres.Username);
        builder.UseSetting("Postgres:Password", postgres.Password);

        builder.UseSetting("Jwt:Key", "order-service-integration-tests-signing-key");

        // Os testes compartilham a Api: o rate limit fica alto para não interferir entre eles.
        builder.UseSetting("RateLimiting:PermitLimit", "1000");

        // Rota protegida que só existe nos testes.
        builder.ConfigureTestServices(services =>
            services.AddControllers().AddApplicationPart(typeof(ProtectedProbeController).Assembly));

        // Cada teste cria os próprios dados.
        builder.UseSetting("Database:SeedOnStartup", "false");
    }
}
