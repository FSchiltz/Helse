using Helse.Api.Data.Models.Common;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using WideLogs;

namespace Helse.Api.Data;

internal class CommonContext(DataConnection db, WideRequest log) : BaseContext(db, log), ICommonContext
{
    public Task<Units?> GetUnitAsync(int unitsId)
    {
        LogCall();
        IQueryable<Units> query = Db.GetTable<Units>()
        .LoadWith(x => x.BaseUnitObject);

        return query.FirstOrDefaultAsync(x => x.Id == unitsId);
    }

    public Task<Units[]> GetUnitsAsync()
    {
        LogCall();
        IQueryable<Units> query = Db.GetTable<Units>().LoadWith(x => x.BaseUnitObject);

        return query.ToArrayAsync();
    }
}
