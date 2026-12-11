namespace OrderService.Infrastructure.Data.Postgres.Options;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public bool ApplyMigrationsOnStartup { get; set; } = true;

    public bool SeedOnStartup { get; set; }
}
