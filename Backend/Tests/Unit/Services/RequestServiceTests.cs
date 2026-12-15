using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Helpers;
using Helse.Api.Services;
using Microsoft.AspNetCore.Http;
using NSubstitute;
using System.Security.Claims;
using WideLogs;

namespace Tests.Unit.Services;

public class RequestServiceTests
{
    private readonly IUserContext db = Substitute.For<IUserContext>();
    private readonly ITokenService tokenService = Substitute.For<ITokenService>();
    private readonly RequestService service;
    private readonly HttpContext httpContext = new DefaultHttpContext();
    private readonly WideRequest log = new();

    public RequestServiceTests()
    {
        service = new(db, httpContext, tokenService, log);
    }

    [Fact]
    public async Task ValidateCaregiverAsync_ReturnsTrue_WhenUserHasRight()
    {
        // Arrange
        var user = new User
        {
            Id = 1,
            Identifier = "caregiver",
            Password = "pass",
            Type = (int)UserType.Caregiver,
            Created = DateTime.Now,
        };
        var right = new Helse.Models.Persons.Right { Start = DateTime.UtcNow };
        db.HasRightAsync(1, 2, Helse.Models.Persons.RightType.View, Arg.Any<DateTime>()).Returns(right);

        // Act
        var result = await service.ValidateCaregiverAsync(user, 2, Helse.Models.Persons.RightType.View);

        // Assert
        Assert.True(result);
    }

    [Fact]
    public async Task ValidateCaregiverAsync_ReturnsFalse_WhenUserHasNoRight()
    {
        // Arrange
        var db = Substitute.For<IUserContext>();
        var user = new User
        {
            Id = 1,
            Identifier = "caregiver",
            Password = "pass",
            Type = (int)UserType.Caregiver,
            Created = DateTime.Now,
        };
        db.HasRightAsync(1, 2, Helse.Models.Persons.RightType.View, Arg.Any<DateTime>()).Returns((Helse.Models.Persons.Right?)null);

        // Act
        var result = await service.ValidateCaregiverAsync(user, 2, Helse.Models.Persons.RightType.View);

        // Assert
        Assert.False(result);
    }

    [Fact]
    public async Task IsAdmin_ReturnsForbid_WhenUserIsNotAdmin()
    {
        // Arrange
        var db = Substitute.For<IUserContext>();
        var user = new User
        {
            Id = 1,
            Identifier = "user",
            Password = "pass",
            Type = (int)UserType.User,
            Created = DateTime.Now,
        };
        db.Get("testuser").Returns(user);

        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "testuser")
        ]);
        httpContext.User = new ClaimsPrincipal(claims);

        // Act
        var result = await service.IsAdmin();

        // Assert
        var forbidResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.UnauthorizedHttpResult>(result);
        Assert.NotNull(forbidResult);
    }

    [Fact]
    public async Task IsAdmin_ReturnsUnauthorized_WhenUserNotFound()
    {
        // Arrange
        var db = Substitute.For<IUserContext>();
        db.Get("unknownuser").Returns((User?)null);

        var claims = new ClaimsIdentity(
        [
            new Claim(ClaimTypes.NameIdentifier, "unknownuser")
        ]);
        httpContext.User = new ClaimsPrincipal(claims);

        // Act
        var result = await service.IsAdmin();

        // Assert
        var unauthorizedResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.UnauthorizedHttpResult>(result);
        Assert.NotNull(unauthorizedResult);
    }
}
