
using System.Data;
using System.Data.Common;
using System.Diagnostics;
using LinqToDB.Common;
using LinqToDB.Interceptors;
using WideLogs;

namespace Helse.Api.Data.Helpers;

internal class SlowQueryLogInterceptor(WideRequest logger) : ICommandInterceptor
{
    private const long SlowQueryThresholdMs = 300;

    private readonly Dictionary<DbCommand, Stopwatch> stopwatches = [];

    public void AfterExecuteReader(CommandEventData eventData, DbCommand command, CommandBehavior commandBehavior, DbDataReader dataReader)
    {
        LogCommand(command);
    }

    public void BeforeReaderDispose(CommandEventData eventData, DbCommand? command, DbDataReader dataReader)
    {
    }

    public Task BeforeReaderDisposeAsync(CommandEventData eventData, DbCommand? command, DbDataReader dataReader)
    {
        return Task.CompletedTask;
    }

    public DbCommand CommandInitialized(CommandEventData eventData, DbCommand command)
    {
        stopwatches[command] = Stopwatch.StartNew();
        return command;
    }

    public Option<int> ExecuteNonQuery(CommandEventData eventData, DbCommand command, Option<int> result)
    {
        LogCommand(command);
        return result;
    }

    public Task<Option<int>> ExecuteNonQueryAsync(CommandEventData eventData, DbCommand command, Option<int> result, CancellationToken cancellationToken)
    {
        LogCommand(command);
        return Task.FromResult(result);
    }

    public Option<DbDataReader> ExecuteReader(CommandEventData eventData, DbCommand command, CommandBehavior commandBehavior, Option<DbDataReader> result)
    {
        return result;
    }

    public Task<Option<DbDataReader>> ExecuteReaderAsync(CommandEventData eventData, DbCommand command, CommandBehavior commandBehavior, Option<DbDataReader> result, CancellationToken cancellationToken)
    {
        return Task.FromResult(result);
    }

    public Option<object?> ExecuteScalar(CommandEventData eventData, DbCommand command, Option<object?> result)
    {
        LogCommand(command);
        return result;
    }

    public Task<Option<object?>> ExecuteScalarAsync(CommandEventData eventData, DbCommand command, Option<object?> result, CancellationToken cancellationToken)
    {
        LogCommand(command);
        return Task.FromResult(result);
    }

    private void LogCommand(DbCommand command)
    {
        if (stopwatches.Remove(command, out var stopwatch))
        {
            stopwatch.Stop();
            var elapsedMs = stopwatch.ElapsedMilliseconds;

            if (elapsedMs > SlowQueryThresholdMs)
            {
                logger.LogWarning("Slow database command executed in {ElapsedMs}ms: {Sql}", elapsedMs, command.CommandText);
            }
            else
            {
                logger.LogTrace("Database command executed in {ElapsedMs}ms: {Sql}", elapsedMs, command.CommandText);
            }
        }
    }
}
