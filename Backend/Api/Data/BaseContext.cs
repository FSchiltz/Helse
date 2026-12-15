using Helse.Api.Data.Helpers;
using LinqToDB.Data;
using WideLogs;

namespace Helse.Api.Data;

internal abstract class BaseContext : IContext
{
    protected BaseContext(DataConnection db, WideRequest log)
    {
        Db = db;
        db.AddInterceptor(new SlowQueryLogInterceptor(log));
        Log = log;
        Log.LogDebug("Using database context {Context}", GetType().Name);
    }

    protected DataConnection Db { get; }

    protected WideRequest Log { get; }

    /// <summary>
    /// <inheritdoc/>
    /// </summary>
    public async Task<ITransaction> BeginTransactionAsync()
    {
        var fromDbTransaction = await Db.BeginTransactionAsync();
        return new Transaction(fromDbTransaction);
    }
}
