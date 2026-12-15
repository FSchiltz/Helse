using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Models.Settings.Admin;
using WideLogs;

namespace Helse.Api.Services.Auth;

internal interface IAuthenticator
{
    Task<(bool, User?)> Connect(Models.Connection user);
}

internal class Authenticator(ISettingsContext settings, IPasswordAuthenticator passwordConnector, IProxyAuthenticator proxyAuth, IOauthAuthenticator oauthAuth, WideRequest log) : IAuthenticator
{
    public async Task<(bool, User?)> Connect(Models.Connection user)
    {
        var logged = false;
        var proxy = await settings.GetSettings<Proxy>(Proxy.Name);
        var oauth = await settings.GetSettings<Oauth>(Oauth.Name);
        User? fromDb = null;
        var authMethod = "password";

        // Unauth call
        if (proxy?.ProxyAuth == true && proxy.Header is not null)
        {
            (logged, fromDb) = await proxyAuth.Connect(proxy);
            if (logged)
            {
                authMethod = "proxy";
            }
        }

        if (!logged && oauth.Enabled && user.Issuer is not null)
        {
            (logged, fromDb) = await oauthAuth.Connect(oauth, user);
            if (logged)
            {
                authMethod = "oauth";
            }
        }

        // Custom auth didn't work, fall back on password
        if (!logged)
        {
            (logged, fromDb) = await passwordConnector.Connect(user);
        }

        log.Set("Auth.Method", authMethod).Set("Auth.Logged", logged);

        return (logged, fromDb);
    }
}
