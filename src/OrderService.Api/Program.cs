using OrderService.Api.Authentication;
using OrderService.Api.ErrorHandling;
using OrderService.Api.Logging;
using OrderService.Api.RateLimiting;
using OrderService.Api.Versioning;
using OrderService.Application;
using OrderService.Application.Abstractions;
using OrderService.Infrastructure.Caching;
using OrderService.Infrastructure.Data.Postgres;
using OrderService.Infrastructure.Data.Queries;
using OrderService.Infrastructure.Security;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, loggerConfig) =>
    loggerConfig.ReadFrom.Configuration(builder.Configuration));

builder.Services.AddProblemDetails();
// Sem o "required" implícito, campos ausentes chegam ao validator; o MVC só rejeita corpo ausente ou malformado.
builder.Services.AddControllers(options => options.SuppressImplicitRequiredAttributeForNonNullableReferenceTypes = true);
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddVersionedApi();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();
builder.Services.AddApplication();
builder.Services.AddHealthChecks();
builder.Services.AddPostgres(builder.Configuration);
builder.Services.AddQueries();
builder.Services.AddCaching(builder.Configuration);
builder.Services.AddSecurity(builder.Configuration);
builder.Services.AddJwtAuthentication();
builder.Services.AddPerIpRateLimiting(builder.Configuration);

var app = builder.Build();

app.UseRequestLogging();
app.UseExceptionHandler();
// Dá corpo ProblemDetails às respostas de erro sem conteúdo (401, 403, 404).
app.UseStatusCodePages();

app.MapControllers();
app.MapHealthChecks("/health").AllowAnonymous();

// O Swagger vem antes da autorização para continuar acessível sem token.
app.UseVersionedSwagger();
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();

await app.Services.InitializeDatabaseAsync();

await app.RunAsync();


// Exposta para o WebApplicationFactory dos testes de integração.
public partial class Program;
