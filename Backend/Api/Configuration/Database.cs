using Microsoft.Data.Sqlite;

namespace Helse.Api.Configuration;

internal enum DatabaseProvider
{
    Sqlite,
    Postgres,
}

internal sealed record DatabaseSettings(DatabaseProvider Provider, string ConnectionString);

internal sealed class DatabaseConfig
{
    public const string Name = "Database";

    public string? Postgres { get; set; }

    public string? Sqlite { get; set; }

    public DatabaseSettings GetSettings()
    {
        if (!string.IsNullOrWhiteSpace(Postgres))
        {
            return new(DatabaseProvider.Postgres, Postgres);
        }

        return new(DatabaseProvider.Sqlite, Sqlite ?? string.Empty);
    }
}