using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace OrderService.IntegrationTests;

public sealed class ApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // Os testes não enviam logs a um Seq real: o sink (segundo item de WriteTo) aponta para uma porta sem serviço.
        builder.UseSetting("Serilog:WriteTo:1:Args:serverUrl", "http://localhost:1");
    }
}
