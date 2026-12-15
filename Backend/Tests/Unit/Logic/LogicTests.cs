using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Services;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using System.Security.Claims;
using WideLogs;

namespace Tests.Unit.Logic;

public abstract class LogicTests
{
    protected readonly WideRequest log = new();

    private protected readonly ISettingsContext settings = Substitute.For<ISettingsContext>();

    private protected IEventContext health = Substitute.For<IEventContext>();

    protected static DefaultHttpContext SetupContext()
    {
        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "test"),
            new Claim("token", "access"),
        ]);

        return new DefaultHttpContext
        {
            User = new ClaimsPrincipal(claims)
        };
    }

    internal static IRequestService SetupUser(UserType user)
    {
        var users = Substitute.For<IRequestService>();
        var userRecord = new User()
        {
            Id = 1,
            Identifier = "",
            Password = "",
            Type = (int)user,
            Created = DateTime.Now,
        };

        users.GetUser().Returns((null, userRecord));
        users.IsAdmin().Returns(user == UserType.Admin ? null : TypedResults.Forbid());

        return users;
    }
}
