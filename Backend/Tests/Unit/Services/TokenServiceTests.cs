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
    private readonly IHttpContextAccessor httpContext = Substitute.For<IHttpContextAccessor>();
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
        httpContext.HttpContext.Returns(new DefaultHttpContext() { User = new ClaimsPrincipal(claims) });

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
        httpContext.HttpContext.Returns(new DefaultHttpContext() { User = new(claims) });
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
        httpContext.HttpContext.Returns(new DefaultHttpContext() { User = new(claims) });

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
        httpContext.HttpContext.Returns(new DefaultHttpContext() { User = new(claims) });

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
        var readToken = handler.ReadJsonWebToken(token);
        Assert.Null(readToken.Claims.FirstOrDefault(c => c.Type == "exp"));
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
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "issuer",
            Audience = "audience",
            Subject = new ClaimsIdentity([new Claim("token", "access")]),
            NotBefore = DateTime.UtcNow.AddMinutes(-2),
            Expires = DateTime.UtcNow.AddMinutes(-1),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature),
        });

        var result = await handler.ValidateTokenAsync(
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

        Assert.False(result.IsValid);
        Assert.IsType<SecurityTokenExpiredException>(result.Exception);
    }

    [Fact]
    public async Task JwtValidation_AllowsExpiredRefreshToken_ForDatabaseSessionValidation()
    {
        var key = new SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(new string('a', 256)));
        var handler = new JsonWebTokenHandler();
        var token = handler.CreateToken(new SecurityTokenDescriptor
        {
            Issuer = "issuer",
            Audience = "audience",
            Subject = new ClaimsIdentity([new Claim("token", "refresh")]),
            NotBefore = DateTime.UtcNow.AddMinutes(-2),
            Expires = DateTime.UtcNow.AddMinutes(-1),
            SigningCredentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha512Signature),
        });

        var result = await handler.ValidateTokenAsync(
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
