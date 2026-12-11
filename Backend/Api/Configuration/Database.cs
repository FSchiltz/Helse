namespace Helse.Api.Configuration;

internal enum DatabaseProvider
{
    Sqlite,
    Postgres,
}

internal sealed class DatabaseConfig
{
    public const string Name = "Database";

    public string? Postgres { get; set; }

    public string? Sqlite { get; set; }

    public DatabaseProvider DatabaseType
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(Postgres))
            {
                return DatabaseProvider.Postgres;
            }

            return DatabaseProvider.Sqlite;
        }
    }
}