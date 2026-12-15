using Helse.Api.Data.Models.Common;

namespace Helse.Api.Data;

internal interface ICommonRepo
{
    Task<Units?> GetUnitAsync(int unit);

    Task<Units[]> GetUnitsAsync();
}
