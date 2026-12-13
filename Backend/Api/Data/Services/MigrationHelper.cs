using System.Reflection;
using DbUp;
using DbUp.Builder;
using Helse.Api.Configuration;
using Helse.Api.Data.Helpers;
using Microsoft.Extensions.Options;
using WideLogs;

namespace Helse.Api.Data.Services;

internal class MigrationService(IOptions<DatabaseConfig> settings, WideRequest logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        string scriptPrefix;
        UpgradeEngineBuilder upgrade;
        string database;

        switch (settings.Value.DatabaseType)
        {
            case DatabaseProvider.Postgres:
                database = settings.Value.Postgres;
                upgrade = GetPostgresUpgrader(database);
                scriptPrefix = ".Data.Scripts.";
                break;
            case DatabaseProvider.Sqlite:
                database = settings.Value.Sqlite.GetSqliteConnectionString();
                upgrade = DeployChanges.To.SqliteDatabase(database);
                scriptPrefix = ".Data.SqliteScripts.";
                break;
            default: throw new InvalidOperationException("Unsupported database provider.");
        }

        var result = upgrade
            .WithScriptNameComparer(new AssemblyInvariantComparer())
            .WithScriptsEmbeddedInAssembly(
                Assembly.GetExecutingAssembly(),
                resourceName => resourceName.Contains(scriptPrefix, StringComparison.Ordinal))
            .LogTo(logger.ToLogger())
            .WithTransactionPerScript()
            .Build()
            .PerformUpgrade();

        if (result.Successful)
        {
            logger.LogInfo("Database migrations completed successfully using {DatabaseProvider}", settings.Value.DatabaseType);
        }
        else
        {
            throw new InvalidOperationException("Migration error" + result.Error);
        }

        return Task.CompletedTask;
    }

    private static UpgradeEngineBuilder GetPostgresUpgrader(string connectionString)
    {
        EnsureDatabase.For.PostgresqlDatabase(connectionString);
        return DeployChanges.To.PostgresqlDatabase(connectionString);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}

/// <summary>
/// Allows renaming the assembly containing the scripts files
/// </summary>
internal class AssemblyInvariantComparer : IComparer<string>
{
    public int Compare(string? x, string? y)
    {
        if (x is null || y is null)
        {
            return -1;
        }

        var xNames = x.Split('.');
        var yNames = y.Split('.');
        if (xNames.Length < 2 || yNames.Length < 2)
        {
            return -1;
        }

        var xName = $"{xNames[^2]}.{xNames[^1]}";
        var yName = $"{yNames[^2]}.{yNames[^1]}";

        return xName.CompareTo(yName, StringComparison.OrdinalIgnoreCase);
    }
}