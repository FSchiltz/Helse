using System.Net;
using Helse.Api.Data;
using Helse.Api.Mappers;
using Helse.Models.Common;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Logic over the management of common object like units
/// </summary>
internal static class CommonLogic
{
    public static RouteGroupBuilder MapCommon(this RouteGroupBuilder api)
    {
        api.MapGet("/units", GetUnitsAsync)
        .RequireAuthorization()
        .Produces<Unit[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static async Task<IResult> GetUnitsAsync(ICommonContext db, HttpContext context, WideRequest logger)
    {
        logger.Scope = "common.units";
        var units = await db.GetUnitsAsync();
        logger.Set("UnitCount", units.Length);
        return TypedResults.Ok(units.Select(x => x.ToUnit()).ToArray());
    }
}