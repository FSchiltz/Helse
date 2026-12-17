using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using Helse.Api.Services;
using NSubstitute;
using System.Security.Claims;
using WideLogs;

namespace Tests.Unit.Services;

public class RequestServiceTests
{
    private readonly IUserRepo db = Substitute.For<IUserRepo>();
    private readonly ITokenService tokenService = Substitute.For<ITokenService>();
    private readonly RequestService service;
    private readonly WideRequest log = new();

    public RequestServiceTests()
    {
        service = new(db, tokenService, log);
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
        var db = Substitute.For<IUserRepo>();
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
        var user = new User
        {
            Id = 1,
            Identifier = "user",
            Password = "pass",
            Type = (int)UserType.User,
            Created = DateTime.Now,
        };
        db.Get("testuser").Returns(user);

        var result = await service.IsAdmin();

        var forbidResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.UnauthorizedHttpResult>(result);
        Assert.NotNull(forbidResult);
    }

    [Fact]
    public async Task IsAdmin_ReturnsUnauthorized_WhenUserNotFound()
    {
        db.Get("unknownuser").Returns((User?)null);
        tokenService.GetUser().Returns("test");

        var result = await service.IsAdmin();

        var unauthorizedResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.UnauthorizedHttpResult>(result);
        Assert.NotNull(unauthorizedResult);
    }

    [Fact]
    public async Task GetUser_CanBeCalledAfterIsAdmin()
    {
        var user = new User
        {
            Id = 1,
            Identifier = "admin",
            Password = "pass",
            Type = (int)UserType.Admin,
            Created = DateTime.Now,
        };
        tokenService.GetUser().Returns("admin");
        db.Get("admin").Returns(user);

        var adminResult = await service.IsAdmin();
        var (userResult, retrievedUser) = await service.GetUser();

        Assert.Null(adminResult);
        Assert.Null(userResult);
        Assert.Same(user, retrievedUser);
        Assert.Equal("admin", log.Fields["Auth.User"]);
    }
}
