using System.Reflection;
using DbUp;
using DbUp.Builder;
using DbUp.Engine;
using Helse.Api.Configuration;
using Microsoft.Extensions.Options;

namespace Helse.Api.Data;

internal class MigrationHelper(IOptions<DatabaseConfig> settings, ILogger<MigrationHelper> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var database = settings.Value.GetSettings();
        UpgradeEngineBuilder upgrade = database.Provider switch
        {
            DatabaseProvider.Postgres => GetPostgresUpgrader(database.ConnectionString),
            DatabaseProvider.Sqlite => DeployChanges.To.SqliteDatabase(database.ConnectionString),
            _ => throw new InvalidOperationException("Unsupported database provider."),
        };

        var scriptPrefix = database.Provider == DatabaseProvider.Sqlite
            ? ".Data.SqliteScripts."
            : ".Data.Scripts.";
        var result = upgrade
            .WithScriptNameComparer(new AssemblyInvariantComparer())
            .WithScriptsEmbeddedInAssembly(
                Assembly.GetExecutingAssembly(),
                resourceName => resourceName.Contains(scriptPrefix, StringComparison.Ordinal))
            .LogTo(logger)
            .WithTransactionPerScript()
            .Build()
            .PerformUpgrade();

        if (result.Successful)
        {
            logger.LogInformation("Migration Db");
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