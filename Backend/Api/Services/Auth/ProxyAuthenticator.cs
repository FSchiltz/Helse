using System.Security.Cryptography;
using Helse.Api.Data;
using Helse.Models.Persons;
using Helse.Models.Settings.Admin;
using WideLogs;

namespace Helse.Api.Services.Auth;

internal interface IProxyAuthenticator
{
    Task<(bool, Data.Models.Persons.User?)> Connect(Proxy settings);
}

internal class ProxyAuthenticator(IUserContext db, IUserService users, IHttpContextAccessor context, WideRequest log) : IProxyAuthenticator
{
    public async Task<(bool, Data.Models.Persons.User?)> Connect(Proxy settings)
    {
        if (context.HttpContext is null || settings.Header is null)
        {
            log.Set("ProxyAuthentication", "header_not_configured");
            return (false, null);
        }

        context.HttpContext.Request.Headers.TryGetValue(settings.Header, out var headers);
        var header = headers.FirstOrDefault();

        if (header is null)
        {
            log.Set("ProxyAuthentication", "header_missing");
            return (false, null);
        }

        var fromDb = await db.Get(header);

        var logged = false;
        if (fromDb is null)
        {
            if (settings.AutoRegister)
            {
                // If auto register and not found, we create it
                await users.CreateUserAsync(new PersonCreation
                {
                    UserName = header,
                    Password = RandomNumberGenerator.GetInt32(100000000, int.MaxValue).ToString(),
                    Types = [UserType.User],
                }, 0);
                log.Set("CreatedUser", header);
                log.Set("ProxyUserAutoRegistered", true);
                logged = true;
                fromDb = await db.Get(header);
                log.Set("ProxyAuthentication", "auto_registered");
            }
            else
            {
                log.Set("ProxyAuthentication", "user_not_found");
            }
        }
        else
        {
            logged = true;
            log.Set("ProxyAuthentication", "success");
        }

        return (logged, fromDb);
    }
}
