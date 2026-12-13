using System.Security.Cryptography;
using Helse.Api.Data;
using Helse.Models.Persons;
using Helse.Models.Settings.Admin;

namespace Helse.Api.Helpers.Auth;

internal static class ProxyAuthHelper
{
    public static async Task<(bool, Data.Models.Persons.User?)> ConnectHeader(IUserContext db, HttpContext context, Proxy settings, ILogger log)
    {
        if (settings.Header is null)
        {
            return (false, null);
        }

        context.Request.Headers.TryGetValue(settings.Header, out var headers);
        var header = headers.FirstOrDefault();

        if (header is null)
        {
            return (false, null);
        }

        var fromDb = await db.Get(header);

        var logged = false;
        if (fromDb is null)
        {
            if (settings.AutoRegister)
            {
                // If auto register and not found, we create it
                var created = await db.CreateUserAsync(new PersonCreation
                {
                    UserName = header,
                    Password = RandomNumberGenerator.GetInt32(100000000, int.MaxValue).ToString(),
                    Types = [UserType.User],
                }, 0);
                log.LogInformation("Automatically registered proxy-authenticated user {UserId}", created.User);
                logged = true;
                fromDb = await db.Get(header);
            }
        }
        else
        {
            logged = true;
        }

        return (logged, fromDb);
    }
}
