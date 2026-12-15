using Helse.Api.Data.Models.Common;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using WideLogs;

namespace Helse.Api.Data;

internal class CommonRepo(DataConnection db, WideRequest log) : BaseRepo(db, log), ICommonRepo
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
