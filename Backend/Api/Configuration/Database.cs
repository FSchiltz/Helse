namespace Helse.Api.Configuration;

public enum DatabaseProvider
{
    Sqlite,
    Postgres,
}

public sealed class DatabaseConfig
{
    public const string Name = "Database";

    public string Postgres { get; set; } = string.Empty;

    public string Sqlite { get; set; } = string.Empty;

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