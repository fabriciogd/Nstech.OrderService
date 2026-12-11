using OrderService.Infrastructure.Data.Postgres.Context;
namespace OrderService.Infrastructure.Data.Postgres.Seeds;

public interface ISeeder
{
    /// <summary>Posição na execução: dados referenciados vêm antes de quem os referencia.</summary>
    int Order { get; }

    /// <summary>Deve ser idempotente: só adiciona o que ainda não existe.</summary>
    Task SeedAsync(AppDbContext context, CancellationToken cancellationToken);
}
