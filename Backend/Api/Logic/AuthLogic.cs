using System.Net;
using System.Text;
using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Helpers.Auth;
using Helse.Models;
using Helse.Models.Admin;
using Helse.Models.Persons;
using Helse.Models.Settings.Admin;
using Microsoft.IdentityModel.Tokens;
using WideLogs;

namespace Helse.Api.Logic;

/// <summary>
/// Logic over user authentication and right
/// </summary>
internal static class AuthLogic
{
    private const string StatusKey = "status";

    public static RouteGroupBuilder MapAuth(this RouteGroupBuilder api)
    {
        /* User endpoints */
        api.MapPost("/auth", AuthAsync)
        .AllowAnonymous()
        .WithDescription("Get a connection token")
        .Produces<ConnectionResponse>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        api.MapGet("/refresh", RefreshAsync)
        .RequireAuthorization()
        .Produces<ConnectionResponse>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        api.MapGet("/status", StatusAsync)
        .AllowAnonymous()
        .WithDescription("Check if the server install is ready")
        .Produces<Status>((int)HttpStatusCode.OK);

        api.MapGet("/logout", LogoutAsync)
        .RequireAuthorization()
        .Produces((int)HttpStatusCode.NoContent)
        .Produces((int)HttpStatusCode.Unauthorized);

        api.MapGet("/sessions", GetSessions)
        .RequireAuthorization()
        .Produces<Session[]>((int)HttpStatusCode.OK)
        .Produces((int)HttpStatusCode.Unauthorized);

        return api;
    }

    public static async Task<IResult> LogoutAsync(IUserContext users, HttpContext context, WideRequest log)
    {
        log.Scope = "auth.logout";
        var isRefresh = context.User.IsRefresh();
        log.Set("IsRefreshToken", isRefresh);
        log.Set("Trace", context.TraceIdentifier);
        if (isRefresh)
        {
            var user = context.User.GetUser(TokenHelper.Refresh);
            var userSession = context.User.GetSession();
            if (user != null && userSession != null)
            {
                log.Set("SessionId", userSession);
                var fromDb = await users.Get(user);
                if (fromDb is not null)
                {
                    log.Set("UserId", fromDb.Id).Set("PersonId", fromDb.PersonId);
                    await users.DeleteSession(fromDb.Id, userSession);
                    log.Set(StatusKey, "success");
                    return TypedResults.NoContent();
                }
            }
        }
        else
        {
            var user = context.User.GetUser(TokenHelper.Access);
            var fromDb = await users.Get(user);
            if (fromDb is not null)
            {
                log.Set("UserId", fromDb.Id).Set("PersonId", fromDb.PersonId);
                await users.DeleteSession(fromDb.Id);
                log.Set(StatusKey, "success");
                return TypedResults.NoContent();
            }
        }

        log.Set(StatusKey, "unauthorized").Set(LogLevel.Warning);
        return TypedResults.Unauthorized();
    }

    public static async Task<IResult> GetSessions(IUserContext users, HttpContext context, WideRequest log)
    {
        log.Scope = "auth.sessions";
        var user = context.User.GetUser();
        if (user != null)
        {
            var fromDb = await users.Get(user);
            if (fromDb is not null)
            {
                log.Set("UserId", fromDb.Id).Set("PersonId", fromDb.PersonId);
                var sessions = await users.GetSessions(fromDb.Id);
                var result = sessions.Select(x => new Models.Persons.Session
                {
                    Ip = x.Ip,
                    Location = x.Location,
                    SessionId = x.SessionId,
                    Start = x.Start,
                    Stop = x.Stop,
                    UserAgent = x.UserAgent,
                }).ToArray();
                log.Set("SessionCount", result.Length);
                log.Set(StatusKey, "success");
                return TypedResults.Ok(result);
            }
        }

        log.Set(StatusKey, "unauthorized");
        return TypedResults.Unauthorized();
    }

    /// <summary>
    /// Return true if the server is correctly installed
    /// If false, some steps are missing:
    ///     - Missing first user
    /// </summary>
    public static async Task<IResult> StatusAsync(ISettingsContext settings, IUserContext users, HttpContext context, WideRequest log)
    {
        log.Scope = "auth.status";
        // check if the server is already init
        var count = await users.Count();

        if (count == 0)
        {
            log.Set("Initialized", false);
            log.Set(StatusKey, "success");
            return TypedResults.Ok(new Status(false, false, null, []));
        }

        var isAuth = false;

        OauthConnection[] oauths = [];
        var oauth = await settings.GetSettings<Oauth>(Oauth.Name);
        log.Set("Initialized", true);
        log.Set("OauthEnabled", oauth.Enabled);
        if (oauth.Enabled)
        {
            oauths = [.. oauth.Providers.Select(p => new OauthConnection(p.Name, p.Url, p.ClientId, p.AutoLogin))];
        }
        else
        {
            // now we check if the user is already auth
            var proxy = await settings.GetSettings<Proxy>(Proxy.Name);
            if (proxy?.ProxyAuth == true && proxy.Header is not null)
            {
                (isAuth, _) = await ProxyAuthHelper.ConnectHeader(users, context, proxy, log);
            }
        }

        log.Set("Authenticated", isAuth);
        log.Set(StatusKey, "success");
        return TypedResults.Ok(new Status(true, isAuth, null, oauths));

    }

    public static async Task<IResult> RefreshAsync(bool keepConnected, IUserContext users, TokenService token, HttpContext context, WideRequest log)
    {
        log.Scope = "auth.refresh";
        log.Set("KeepConnected", keepConnected);

        var user = context.User.GetUser(TokenHelper.Refresh);
        var userSession = context.User.GetSession();
        if (user != null && userSession != null)
        {
            log.Set("SessionId", userSession);
            // the refresh token is valid
            var fromDb = await users.Get(user);
            if (fromDb is not null)
            {
                log.Set("UserId", fromDb.Id).Set("PersonId", fromDb.PersonId);
                var session = await users.GetSession(fromDb.Id, userSession);

                if (session != null && session.Stop >= DateTime.UtcNow)
                {
                    var roles = GetRoles(fromDb.Type);
                    var (access, refresh) = await GetToken(token, users, context, fromDb, keepConnected, userSession);

                    log.Set(StatusKey, "success");
                    return TypedResults.Ok(new ConnectionResponse(fromDb.Identifier, access, refresh, roles));
                }
            }
        }

        log.Set(StatusKey, "unauthorized").Set(LogLevel.Warning);
        return TypedResults.Unauthorized();
    }

    /// <summary>
    /// Connect and get a token
    /// </summary>
    /// <returns></returns>
    public static async Task<IResult> AuthAsync(Connection user, ISettingsContext settings, IUserContext users, TokenService token, HttpContext context, WideRequest log)
    {
        log.Scope = "auth.login";
        log.Set("KeepConnected", user.KeepConnected);

        var proxy = await settings.GetSettings<Proxy>(Proxy.Name);
        var oauth = await settings.GetSettings<Oauth>(Oauth.Name);
        var logged = false;
        User? fromDb = null;
        var authMethod = "password";

        // Unauth call
        if (proxy?.ProxyAuth == true && proxy.Header is not null)
        {
            (logged, fromDb) = await ProxyAuthHelper.ConnectHeader(users, context, proxy, log);
            if (logged)
            {
                authMethod = "proxy";
            }
        }

        if (!logged && oauth.Enabled && user.Issuer is not null)
        {
            (logged, fromDb) = await OauthHelper.ConnectOauth(users, oauth, user, log);
            if (logged)
            {
                authMethod = "oauth";
            }
        }

        // Custom auth didn't work, fall back on password
        if (!logged)
        {
            (logged, fromDb) = await PasswordHelper.ConnectPassword(user, users, log);
        }
        log.Set("AuthenticationMethod", authMethod);

        if (!logged || fromDb is null)
        {
            log.Set(StatusKey, "unauthorized").Set(LogLevel.Warning);
            return TypedResults.Unauthorized();
        }

        log.Set("UserId", fromDb.Id).Set("PersonId", fromDb.PersonId);
        var roles = GetRoles(fromDb.Type);

        var (access, refresh) = await GetToken(token, users, context, fromDb, user.KeepConnected, null);

        log.Set(StatusKey, "success");
        return TypedResults.Ok(new ConnectionResponse(fromDb.Identifier, access, refresh, roles));
    }

    private static async Task<(string Access, string Refresh)> GetToken(TokenService token, IUserContext users, HttpContext context, User fromDb, bool keepConnected, string? oldToken)
    {
        var accessToken = token.GetAccessToken(fromDb);
        var sessionId = Guid.NewGuid();
        var refreshValidity = token.TokenValidity(true, keepConnected);
        var refreshToken = token.GetRefreshToken(fromDb, sessionId);

        var userIp = context.Connection.RemoteIpAddress?.ToString();
        var userSession = new Sessions()
        {
            SessionId = sessionId.ToString(),
            Start = DateTime.UtcNow,
            Stop = refreshValidity,
            UserId = fromDb.Id,
            UserAgent = context.Request.Headers.UserAgent.ToString(),
            Ip = userIp,
            Location = null,
        };

        // clean up old sessions
        // TODO, mark deleted if still valid so we can check for token reuse
        if (oldToken is not null)
        {
            await users.DeleteSession(fromDb.Id, oldToken);
        }
        await users.AddSession(userSession);

        return (accessToken, refreshToken);
    }

    private static Helse.Models.Persons.UserType[] GetRoles(int type)
    {
        return [.. Enum.GetValues<Data.Models.Persons.UserType>()
                              .Where(e => e != Data.Models.Persons.UserType.Patient && ((Data.Models.Persons.UserType)type).HasFlag(e))
                              .Cast<Helse.Models.Persons.UserType>()];
    }

    internal static SymmetricSecurityKey GenerateKey(string keyConfig)
    {
        var keyText = Encoding.UTF8.GetBytes(keyConfig).Take(512).ToArray();
        var generatedKey = new byte[512];
        var startAt = generatedKey.Length - keyText.Length;
        Array.Copy(keyText, 0, generatedKey, startAt, keyText.Length);
        return new SymmetricSecurityKey(generatedKey);
    }
}