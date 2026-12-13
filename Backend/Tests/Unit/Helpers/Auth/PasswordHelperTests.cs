using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Helpers.Auth;
using Helse.Models;
using Microsoft.Extensions.Logging;
using NSubstitute;
using WideLogs;

namespace Tests.Unit.Helpers.Auth;

public class PasswordHelperTests
{
    [Fact]
    public async Task ConnectPassword_ReturnsTrue_WhenPasswordIsCorrect()
    {
        // Arrange
        var authEvent = new WideRequest
        {
            Scope = "auth.login"
        };
        var db = Substitute.For<IUserContext>();
        const string password = "TestPassword123!";
        var hash = TokenService.Hash(password);

        db.Get("testuser").Returns(new User()
        {
            Id = 1,
            Identifier = "",
            Password = hash,
            Type = 1,
            Created = DateTime.Now,
        });

        var user = new Connection("testuser", password, null, null);

        // Act
        var (success, token) = await PasswordHelper.ConnectPassword(user, db, authEvent);

        // Assert
        Assert.True(success);
        Assert.NotNull(token);
    }

    [Fact]
    public async Task ConnectPassword_ReturnsFalse_WhenPasswordIsIncorrect()
    {
        // Arrange
        var authEvent = new WideRequest()
        {
            Scope = "auth.login"
        };
        var logger = new CapturingLogger();
        var db = Substitute.For<IUserContext>();
        const string correctPassword = "TestPassword123!";
        const string wrongPassword = "WrongPassword456!";
        var hash = TokenService.Hash(correctPassword);

        db.Get("testuser").Returns(new User()
        {
            Id = 1,
            Identifier = "",
            Password = hash,
            Type = 1,
            Created = DateTime.Now,
        });

        var user = new Connection("testuser", wrongPassword, null, null);

        // Act
        var (success, token) = await PasswordHelper.ConnectPassword(user, db, authEvent);

        // Assert
        Assert.False(success);
        Assert.Null(token);
        authEvent.LogInfo("status", "unauthorized");
        var entry = Assert.Single(logger.Entries);
        Assert.Contains(entry.State, property =>
            property.Key == "PasswordAuthentication" && Equals(property.Value, "invalid_password"));
    }

    [Fact]
    public async Task ConnectPassword_ReturnsFalse_WhenUserNotFound()
    {
        // Arrange
        var authEvent = new WideRequest
        {
            Scope = "auth.login"
        };
        var db = Substitute.For<IUserContext>();

        db.Get("unknownuser").Returns(default(User?));
        var user = new Connection("unknownuser", "password", null, null);

        // Act
        var (success, token) = await PasswordHelper.ConnectPassword(user, db, authEvent);

        // Assert
        Assert.False(success);
        Assert.Null(token);
    }

    [Fact]
    public async Task UpdatePasswordAsync_UpdatesPasswordInDatabase()
    {
        // Arrange
        var db = Substitute.For<IUserContext>();
        const string password = "NewPassword456!";

        // Act
        await PasswordHelper.UpdatePasswordAsync(1, password, db);

        // Assert
        await db.Received(1).UpdatePassword(1, Arg.Any<string>());
    }

    private sealed class CapturingLogger : ILogger
    {
        public List<(LogLevel Level, KeyValuePair<string, object?>[] State)> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            var properties = state is IEnumerable<KeyValuePair<string, object?>> values
                ? values.ToArray()
                : Array.Empty<KeyValuePair<string, object?>>();
            Entries.Add((logLevel, properties));
        }
    }
}
