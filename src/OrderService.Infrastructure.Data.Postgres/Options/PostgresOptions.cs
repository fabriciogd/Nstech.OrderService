using System.ComponentModel.DataAnnotations;
using Npgsql;

namespace OrderService.Infrastructure.Data.Postgres.Options;

public sealed class PostgresOptions
{
    public const string SectionName = "Postgres";

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 5432;

    [Required]
    public string Database { get; set; } = string.Empty;

    [Required]
    public string User { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public SslMode SslMode { get; set; } = SslMode.Prefer;

    public bool Pooling { get; set; } = true;

    [Range(1, 1000)]
    public int MaxPoolSize { get; set; } = 50;

    [Range(1, 600)]
    public int CommandTimeout { get; set; } = 30;

    public string ToConnectionString() => new NpgsqlConnectionStringBuilder
    {
        Host = Host,
        Port = Port,
        Database = Database,
        Username = User,
        Password = Password,
        SslMode = SslMode,
        Pooling = Pooling,
        MaxPoolSize = MaxPoolSize,
        CommandTimeout = CommandTimeout
    }.ConnectionString;
}
