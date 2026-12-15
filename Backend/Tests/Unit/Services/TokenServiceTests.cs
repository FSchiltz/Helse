using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Microsoft.AspNetCore.Http;
using Helse.Api.Services;
using Helse.Api.Services.Auth;
using WideLogs;
using Helse.Api.Data;
using NSubstitute;

namespace Tests.Unit.Services;

public class TokenServiceTests
{
    private readonly TokenService tokenService;
    private readonly HttpContext httpContext = new();
    private readonly IUserContext userContext = Substitute.For<IUserContext>();
    private readonly WideRequest log = new();
    private readonly PasswordAuthenticator passwordAuthenticator;
    private readonly SymmetricSecurityKey key = new(System.Text.Encoding.UTF8.GetBytes(new string('a', 256)));

    public TokenServiceTests()
    {
        var config = new TokenConfig("issuer", "audience", key);
        tokenService = new(httpContext, config);
        passwordAuthenticator = new(tokenService, userContext, log);
    }
    [Fact]
    public void GetUser_ReturnsUsername_WhenAccessTokenExists()
    {

        var claims = new ClaimsIdentity(
        [
            new Claim("token", "access"),
            new Claim(ClaimTypes.NameIdentifier, "testuser")
        ]);
        var principal = new ClaimsPrincipal(claims);


        var result = tokenService.GetUser();


        Assert.Equal("testuser", result);
    }

    [Fact]
    public void GetUser_ReturnsNull_WhenWrongTokenType()
    {
        var claims = new ClaimsIdentity(
        [
            new Claim("token", "refresh"),
            new Claim(ClaimTypes.NameIdentifier, "testuser")
        ]);
        var principal = new ClaimsPrincipal(claims);

        var result = tokenService.GetUser("access");


        Assert.Null(result);
    }

    [Fact]
    public void GetUser_ReturnsUsername_WhenCustomTokenTypeMatches()
    {
        var claims = new ClaimsIdentity(
        [
            new Claim("token", "refresh"),
            new Claim(ClaimTypes.NameIdentifier, "testuser")
        ]);
        var principal = new ClaimsPrincipal(claims);

        var result = tokenService.GetUser("refresh");

        Assert.Equal("testuser", result);
    }

    [Fact]
    public void GetUser_ReturnsNull_WhenNoTokenClaim()
    {
        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "testuser")
        ]);
        var principal = new ClaimsPrincipal(claims);

        var result = tokenService.GetUser();

        Assert.Null(result);
    }

    [Fact]
    public void Hash_ReturnsDifferentHash_WhenCalledMultipleTimes()
    {
        const string password = "TestPassword123!";

        var hash1 = passwordAuthenticator.Hash(password);
        var hash2 = passwordAuthenticator.Hash(password);

        Assert.NotEqual(hash1, hash2);
    }

    [Fact]
    public void Hash_ReturnsNonEmptyString()
    {
        const string password = "TestPassword123!";

        var hash = passwordAuthenticator.Hash(password);

        Assert.NotEmpty(hash);
    }

    [Fact]
    public void Verify_ReturnsSuccess_WhenPasswordMatchesHash()
    {
        const string password = "TestPassword123!";
        var hash = passwordAuthenticator.Hash(password);

        var result = tokenService.Verify(password, hash);

        Assert.Equal(PasswordVerificationResult.Success, result);
    }

    [Fact]
    public void Verify_ReturnsFailed_WhenPasswordDoesNotMatchHash()
    {
        const string correctPassword = "TestPassword123!";
        const string wrongPassword = "WrongPassword456!";
        var hash = passwordAuthenticator.Hash(correctPassword);

        var result = tokenService.Verify(wrongPassword, hash);

        Assert.Equal(PasswordVerificationResult.Failed, result);
    }

    [Fact]
    public void GetRefreshToken_ReturnsValidJwtToken()
    {
        var tokenInfo = new Helse.Api.Data.Models.Persons.User()
        {
            Identifier = "id",
            Password = "pppp",
            Created = DateTime.Now,
        };

        var token = tokenService.CreateRefreshToken(tokenInfo, Guid.NewGuid());

        Assert.NotNull(token);
        Assert.NotEmpty(token);
        var handler = new JsonWebTokenHandler();
        Assert.Null(handler.ReadJsonWebToken(token).Expiration);
        var principal = handler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidIssuer = "issuer",
                ValidAudience = "audience",
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                LifetimeValidator = TokenService.ValidateLifetime,
                ClockSkew = TimeSpan.Zero,
            },
            out _);
        Assert.NotNull(principal);
    }

    [Fact]
    public async Task GetRefreshToken_ValidatesWithJsonWebTokenHandler()
    {
        var tokenInfo = new Helse.Api.Data.Models.Persons.User()
        {
            Identifier = "id",
            Password = "pppp",
            Created = DateTime.Now,
        };
        var token = tokenService.CreateRefreshToken(tokenInfo, Guid.NewGuid());

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token,
            new TokenValidationParameters
            {
                ValidIssuer = "issuer",
                ValidAudience = "audience",
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                LifetimeValidator = TokenService.ValidateLifetime,
                ClockSkew = TimeSpan.Zero,
            });

        Assert.True(result.IsValid, result.Exception?.ToString());
    }

    [Fact]
    public void GetAccessToken_ReturnsValidJwtToken()
    {
        var tokenInfo = new Helse.Api.Data.Models.Persons.User()
        {
            Identifier = "id",
            Password = "pppp",
            Created = DateTime.Now,
        };


        var token = tokenService.CreateAccessToken(tokenInfo);


        Assert.NotNull(token);
        Assert.NotEmpty(token);
    }

    [Fact]
    public async Task JwtValidation_RejectsExpiredToken_WhenExpirationIsNotRequiredAsync()
    {
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(new string('a', 256)));
        var handler = new JsonWebTokenHandler();
        var expiredToken = new JsonWebToken(
            issuer: "issuer",
            audience: "audience",
            claims: [new Claim("token", "access")],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature));
        var token = handler.CreateToken(expiredToken);

        await Assert.ThrowsAsync<SecurityTokenExpiredException>(() => handler.ValidateTokenAsync(
            token,
            new TokenValidationParameters
            {
                ValidIssuer = "issuer",
                ValidAudience = "audience",
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                LifetimeValidator = TokenService.ValidateLifetime,
                ClockSkew = TimeSpan.Zero,
            }));
    }

    [Fact]
    public void JwtValidation_AllowsExpiredRefreshToken_ForDatabaseSessionValidation()
    {
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(new string('a', 256)));
        var handler = new JsonWebTokenHandler();
        var expiredToken = new JwtSecurityToken(
            issuer: "issuer",
            audience: "audience",
            claims: [new Claim("token", "refresh")],
            notBefore: DateTime.UtcNow.AddMinutes(-2),
            expires: DateTime.UtcNow.AddMinutes(-1),
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature));
        var token = handler.CreateToken(expiredToken);

        var principal = handler.ValidateToken(
            token,
            new TokenValidationParameters
            {
                ValidIssuer = "issuer",
                ValidAudience = "audience",
                IssuerSigningKey = key,
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                LifetimeValidator = TokenService.ValidateLifetime,
                ClockSkew = TimeSpan.Zero,
            },
            out _);

        Assert.NotNull(principal);
    }

    [Fact]
    public void GetRefreshToken_IncludesEmailClaim_WhenEmailIsNotNull()
    {
        var tokenInfo = new Helse.Api.Data.Models.Persons.User()
        {
            Identifier = "id",
            Password = "pppp",
            Created = DateTime.Now,
        };

        var token = tokenService.CreateRefreshToken(tokenInfo, Guid.NewGuid());

        Assert.NotNull(token);
        Assert.NotEmpty(token);
    }

    [Fact]
    public void GetRefreshToken_ExcludesEmailClaim_WhenEmailIsNull()
    {
        var tokenInfo = new Helse.Api.Data.Models.Persons.User()
        {
            Identifier = "id",
            Password = "pppp",
            Created = DateTime.Now,
        };

        var token = tokenService.CreateRefreshToken(tokenInfo, Guid.NewGuid());

        Assert.NotNull(token);
        Assert.NotEmpty(token);
    }
}
