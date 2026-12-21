using Helse.Api.Data;
using LinqToDB;
using LinqToDB.Data;
using LinqToDB.Mapping;
using System.Diagnostics;
using WideLogs;

namespace Tests.Unit.Data;

public abstract class ContextTests(DatabaseFixture fixture)
{
    private protected readonly WideRequest _interceptor = new();

    protected async Task<DataConnection> GetDb()
    {
        var temp = await fixture.GetTempDB();
        var mapper = new MappingSchema(); mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

        var db = new DataConnection(new DataOptions().UsePostgreSQL(temp).UseMappingSchema(mapper));

        await DatabaseFixture.InitForUnit(db);
        return db;
    }

    protected async Task ApplyAuditHistoryMigration(DataConnection db)
    {
        var assembly = typeof(MetricRepo).Assembly;
        var resourceName = assembly.GetManifestResourceNames()
            .Single(name => name.EndsWith("Data.Scripts.031-AuditHistory.sql", StringComparison.Ordinal));
        await using var stream = assembly.GetManifestResourceStream(resourceName)!;
        using var reader = new StreamReader(stream);
        await db.ExecuteAsync(await reader.ReadToEndAsync());
    }

    /// <summary>
    /// Shared PostgreSQL regression checks used by the metric and event context tests.
    /// </summary>
    protected async Task AssertAuditWritePerformanceAsync(
        DataConnection db,
        string historyTable,
        string sourceTable,
        string triggerName,
        Func<int, Task> updateAsync,
        Func<Task> noOpUpdateAsync)
    {
        Assert.Equal(0, await GetScalarAsync(db, $"SELECT COUNT(*)::bigint AS Value FROM {historyTable}"));

        // Initial creation is deliberately not captured; no-op updates must not be captured either.
        await noOpUpdateAsync();
        Assert.Equal(0, await GetScalarAsync(db, $"SELECT COUNT(*)::bigint AS Value FROM {historyTable}"));

        var initialDatabaseSize = await GetScalarAsync(db, "SELECT pg_database_size(current_database())::bigint AS Value");

        const int iterations = 300;
        var withHistory = await MeasureUpdatesAsync(updateAsync, iterations);

        Assert.Equal(iterations, await GetScalarAsync(db, $"SELECT COUNT(*)::bigint AS Value FROM {historyTable}"));
        var databaseSize = await GetScalarAsync(db, "SELECT pg_database_size(current_database())::bigint AS Value");
        var growth = databaseSize - initialDatabaseSize;
        Assert.True(growth < 2 * 1024 * 1024,
            $"Audit history grew the database by {growth:N0} bytes for {iterations} small edits.");

        await db.ExecuteAsync($"DROP TRIGGER {triggerName} ON {sourceTable}");
        var withoutHistory = await MeasureUpdatesAsync(updateAsync, iterations);

        // A broad regression bound catches unexpectedly expensive synchronous trigger work
        // without turning this into a machine-sensitive microbenchmark.
        Assert.True(withHistory <= (withoutHistory * 5) + TimeSpan.FromMilliseconds(100),
            $"Writes with history took {withHistory.TotalMilliseconds:N1} ms; baseline took {withoutHistory.TotalMilliseconds:N1} ms.");
    }

    private static async Task<TimeSpan> MeasureUpdatesAsync(Func<int, Task> updateAsync, int iterations)
    {
        var stopwatch = Stopwatch.StartNew();
        for (var i = 0; i < iterations; i++)
            await updateAsync(i);
        stopwatch.Stop();
        return stopwatch.Elapsed;
    }

    private static async Task<long> GetScalarAsync(DataConnection db, string sql)
    {
        var result = await db.FromSql<AuditHistoryScalar>(sql)
            .FirstAsync(token: TestContext.Current.CancellationToken);
        return result.Value;
    }

    private sealed class AuditHistoryScalar
    {
        [Column]
        public long Value { get; set; }
    }
}
