using OrderService.Api.Logging;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfig) =>
    loggerConfig.ReadFrom.Configuration(builder.Configuration));

builder.Services.AddProblemDetails();
builder.Services.AddControllers();
builder.Services.AddHealthChecks();

var app = builder.Build();

app.UseRequestLogging();
app.UseExceptionHandler();

app.MapControllers();
app.MapHealthChecks("/health");

await app.RunAsync();


// Exposta para o WebApplicationFactory dos testes de integração.
public partial class Program;
