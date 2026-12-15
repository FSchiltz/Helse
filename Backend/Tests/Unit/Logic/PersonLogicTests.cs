using Helse.Api.Data;
using Helse.Api.Logic;
using NSubstitute;
using WideLogs;

namespace Tests.Unit.Logic;

public class PersonLogicTests : LogicTests
{
    private readonly IUserContext _db = Substitute.For<IUserContext>();
    [Fact]
    public async Task GetAsync_ReturnsUsers_WhenAdmin()
    {
        // Arrange        
        var users = SetupUser(Helse.Api.Data.Models.Persons.UserType.Admin);
        var context = SetupContext();

        _db.GetUsers().Returns(
        [
            new(new Helse.Api.Data.Models.Persons.User { Id = 1, Identifier = "test", Password = "pass",
            Created = DateTime.Now, }, new Helse.Api.Data.Models.Persons.Person { Id = 1, Name = "Test",
            Created = DateTime.Now, })
        ]);
        _db.GetRights(Arg.Any<DateTime>()).Returns([]);

        // Act
        var result = await PersonLogic.GetAsync(users, _db, log);

        // Assert
        var okResult = Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.Ok<IEnumerable<Helse.Models.Persons.Person>>>(result);
        Assert.NotNull(okResult.Value);
    }

    [Fact]
    public async Task GetAsync_ReturnsForbid_WhenNotAdmin()
    {
        // Arrange
        var users = SetupUser(Helse.Api.Data.Models.Persons.UserType.User);

        // Act
        var result = await PersonLogic.GetAsync(users, _db, log);

        // Assert
        Assert.IsType<Microsoft.AspNetCore.Http.HttpResults.ForbidHttpResult>(result);
    }
}