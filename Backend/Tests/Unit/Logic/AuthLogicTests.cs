using Helse.Api.Data;
using Helse.Api.Logic;
using Helse.Api.Services.Auth;
using Helse.Models.Admin;
using Helse.Models.Settings.Admin;
using NSubstitute;

namespace Tests.Unit.Logic;

public class AuthLogicTests : LogicTests
{
    private readonly IProxyAuthenticator proxyAuth = Substitute.For<IProxyAuthenticator>();
    [Fact]
    public async Task StatusAsync_ReturnsNotInit_WhenNoUsers()
    {
        // Arrange
        var settings = Substitute.For<ISettingsContext>();
        var users = Substitute.For<IUserContext>();
        users.Count().Returns(0);

        // Act
        var result = await AuthLogic.StatusAsync(settings, users, proxyAuth, log);

        // Assert
        var statusResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Ok<Status>>(result);
        Assert.NotNull(statusResult);
        Assert.NotNull(statusResult.Value);
        Assert.False(statusResult.Value.Init);
    }

    [Fact]
    public async Task StatusAsync_ReturnsInit_WhenUsersExist()
    {
        // Arrange
        var settings = Substitute.For<ISettingsContext>();
        var users = Substitute.For<IUserContext>();
        users.Count().Returns(1);
        var oauth = new Oauth
        {
            Enabled = true,
            Providers = [ new OauthProvider() { Name = "TestProvider",
            ClaimsUrl = "",
            ClientSecret = "",
            Tokenurl = "",
             AutoRegister = true,
         Url = "http://oauth.com", ClientId = "client123", AutoLogin = true }],
        };
        settings.GetSettings<Oauth>(Oauth.Name).Returns(oauth);

        // Act
        var result = await AuthLogic.StatusAsync(settings, users, proxyAuth, log);

        // Assert
        var statusResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Ok<Status>>(result);
        Assert.NotNull(statusResult);
        Assert.NotNull(statusResult.Value);
        Assert.True(statusResult.Value.Init);
    }

    [Fact]
    public async Task StatusAsync_ReturnsOauthDetails_WhenOauthEnabled()
    {
        // Arrange
        var settings = Substitute.For<ISettingsContext>();
        var oauth = new Oauth
        {
            Enabled = true,
            Providers = [ new OauthProvider() { Name = "TestProvider",
            ClaimsUrl = "",
            ClientSecret = "",
            Tokenurl = "",
             AutoRegister = true,
         Url = "http://oauth.com", ClientId = "client123", AutoLogin = true }],
        };
        settings.GetSettings<Oauth>(Oauth.Name).Returns(oauth);
        var users = Substitute.For<IUserContext>();
        users.Count().Returns(1);

        // Act
        var result = await AuthLogic.StatusAsync(settings, users, proxyAuth, log);

        // Assert
        var statusResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Ok<Status>>(result);
        Assert.NotNull(statusResult.Value);
        Assert.True(statusResult.Value.Init);
        Assert.Equal("http://oauth.com", statusResult.Value.Oauths[0].Url);
        Assert.Equal("client123", statusResult.Value.Oauths[0].ClientId);
        Assert.True(statusResult.Value.Oauths[0].AutoLogin);
    }

    [Fact]
    public async Task StatusAsync_LogsAndRethrowsExceptions()
    {
        var exception = new InvalidOperationException("Database unavailable");
        var settings = Substitute.For<ISettingsContext>();
        var users = Substitute.For<IUserContext>();
        users.Count().Returns(_ => Task.FromException<long>(exception));

        var thrown = await Assert.ThrowsAsync<InvalidOperationException>(
            () => AuthLogic.StatusAsync(settings, users, proxyAuth, log));

        Assert.Equal("auth.status", log.Scope);
    }
}
