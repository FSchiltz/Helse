using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Identity;
using Helse.Api.Data.Models.Persons;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Helse.Api.Services;

internal record TokenConfig(string Issuer, string Audience, SymmetricSecurityKey Key)
{
    public long Validity { get; init; }

    public long RefreshValidity { get; init; }

    public long KeepAliveRefreshValidity { get; init; }
}

internal record TokenCreationInfo(string AccessToken, string RefreshToken, Sessions Session);

internal interface ITokenService
{
    const string Access = "access";
    const string Refresh = "refresh";

    bool IsRefresh();
    string? GetSession();
    string? GetUser(string tokenType = Access);
    PasswordVerificationResult Verify(string password, string hash);
    string CreateAccessToken(User info);
    string CreateRefreshToken(User info, Guid sessionId);
    DateTime TokenValidity(bool longLife = false, bool keepConnected = false);
    TokenCreationInfo GenerateTokens(User fromDb, bool keepConnected);
}

internal class TokenService(IHttpContextAccessor httpContext, TokenConfig config) : ITokenService
{
    public PasswordVerificationResult Verify(string password, string hash)
    {
        return new PasswordHasher<User>().VerifyHashedPassword(User.Empty, hash, password);
    }

    public DateTime TokenValidity(bool longLife = false, bool keepConnected = false)
    {
        if (longLife)
        {
            var duration = config.RefreshValidity;
            if (keepConnected)
            {
                duration = config.KeepAliveRefreshValidity;
            }

            return DateTime.UtcNow.AddMinutes(duration);
        }

        return DateTime.UtcNow.AddMinutes(config.Validity);
    }

    public string CreateRefreshToken(User info, Guid sessionId)
    {
        var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.NameId, info.Identifier),
                new("token", "refresh"),
                new("session", sessionId.ToString()),
             };

        return CreateToken(claims, null);
    }

    public string CreateAccessToken(User info)
    {
        var claims = new List<Claim>
            {
                new(JwtRegisteredClaimNames.NameId, info.Identifier),
                new ("token", "access"),
             };

        return CreateToken(claims, TokenValidity());
    }

    private string CreateToken(List<Claim> claims, DateTime? expires)
    {
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = expires,
            Issuer = config.Issuer,
            Audience = config.Audience,
            SigningCredentials = new SigningCredentials(config.Key, SecurityAlgorithms.HmacSha512Signature)
        };
        var tokenHandler = new JsonWebTokenHandler
        {
            SetDefaultTimesOnTokenCreation = expires is not null,
        };
        var token = tokenHandler.CreateToken(tokenDescriptor);
        return tokenHandler.CreateToken(token);
    }

    public static bool ValidateLifetime(
        DateTime? notBefore,
        DateTime? expires,
        SecurityToken securityToken,
        TokenValidationParameters validationParameters)
    {
        if (securityToken is JsonWebToken jsonToken
            && jsonToken.TryGetClaim("token", out var refreshClaim)
            && refreshClaim.Value == ITokenService.Refresh)
        {
            return true;
        }

        var lifetimeParameters = validationParameters.Clone();
        lifetimeParameters.LifetimeValidator = null;
        Validators.ValidateLifetime(notBefore, expires, securityToken, lifetimeParameters);
        return true;
    }

    public bool IsRefresh()
    {
        return httpContext.HttpContext?.User.Claims.Any(x => x.Type == "token" && x.Value == ITokenService.Refresh) ?? false;
    }

    public string? GetSession()
    {
        if (httpContext.HttpContext is null || !httpContext.HttpContext.User.Claims.Any(x => x.Type == "token" && x.Value == ITokenService.Refresh))
        {
            // Wrong token type
            return null;
        }
        var claim = httpContext.HttpContext.User.Claims.FirstOrDefault(x => x.Type.EndsWith("session", StringComparison.OrdinalIgnoreCase));
        if (claim?.Value is null)
        {
            return null;
        }

        return claim.Value;
    }

    public string? GetUser(string tokenType = ITokenService.Access)
    {
        if (httpContext.HttpContext is null || !httpContext.HttpContext.User.Claims.Any(x => x.Type == "token" && x.Value == tokenType))
        {
            // Wrong token type
            return null;
        }
        var claim = httpContext.HttpContext.User.Claims.FirstOrDefault(x => x.Type.EndsWith("nameidentifier", StringComparison.OrdinalIgnoreCase));

        return claim?.Value;
    }

    public TokenCreationInfo GenerateTokens(User fromDb, bool keepConnected)
    {
        var accessToken = CreateAccessToken(fromDb);
        var sessionId = Guid.NewGuid();
        var refreshValidity = TokenValidity(true, keepConnected);
        var refreshToken = CreateRefreshToken(fromDb, sessionId);
        var userIp = httpContext.HttpContext?.Connection.RemoteIpAddress?.ToString();
        var userSession = new Sessions()
        {
            SessionId = sessionId.ToString(),
            Start = DateTime.UtcNow,
            Stop = refreshValidity,
            UserId = fromDb.Id,
            UserAgent = httpContext.HttpContext?.Request.Headers.UserAgent.ToString(),
            Ip = userIp,
            Location = null,
        };


        return new(accessToken, refreshToken, userSession);
    }
}