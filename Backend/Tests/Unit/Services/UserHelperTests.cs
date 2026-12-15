using Helse.Api.Data;
using Helse.Api.Services;
using Helse.Api.Services.Auth;
using Helse.Models.Persons;
using NSubstitute;
using WideLogs;

namespace Tests.Unit.Services;

public class UserServiceTests
{
    private readonly IUserContext users = Substitute.For<IUserContext>();
    private readonly WideRequest log = new();
    private readonly IPasswordAuthenticator authenticator = Substitute.For<IPasswordAuthenticator>();
    private readonly UserService service;

    public UserServiceTests()
    {
        service = new(users, authenticator, log);
    }

    [Fact]
    public async Task CreateUserAsync_CreatesUserWithTransaction_WhenTypeIsUser()
    {
        var newUser = new PersonCreation
        {
            Name = "John",
            Surname = "Doe",
            UserName = "johndoe",
            Password = "password123",
            Types = [UserType.User]
        };

        users.InsertPerson(newUser).Returns(1L);
        users.InsertUser(newUser, 1L, Arg.Any<string>()).Returns(1L);

        await service.CreateUserAsync(newUser, 1L);

        await users.Received(1).InsertPerson(newUser);
        await users.Received(1).InsertUser(newUser, 1L, Arg.Any<string>());
    }

    [Fact]
    public async Task CreateUserAsync_CreatesUserWithTransaction_WhenTypeIsAdmin()
    {
        var newUser = new PersonCreation
        {
            Name = "Admin",
            Surname = "User",
            UserName = "admin",
            Password = "adminpass",
            Types = [UserType.Admin]
        };

        users.InsertPerson(newUser).Returns(2L);
        users.InsertUser(newUser, 2L, Arg.Any<string>()).Returns(1L);

        await service.CreateUserAsync(newUser, 1L);

        await users.Received(1).InsertPerson(newUser);
        await users.Received(1).InsertUser(newUser, 2L, Arg.Any<string>());
    }

    [Fact]
    public async Task CreateUserAsync_AddsRights_WhenTypeIsNotUserOrAdmin()
    {
        var newUser = new PersonCreation
        {
            Name = "Caregiver",
            Surname = "User",
            Types = []
        };

        users.InsertPerson(newUser).Returns(3L);
        users.AddRight(Arg.Any<long>(), Arg.Any<long>(), Arg.Any<RightType>()).Returns(Task.CompletedTask);

        await service.CreateUserAsync(newUser, 1L);

        await users.Received(1).InsertPerson(newUser);
        await users.Received(1).AddRight(1L, 3L, RightType.Edit);
        await users.Received(1).AddRight(1L, 3L, RightType.View);
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsArgumentException_WhenUserNameIsNull()
    {
        var transaction = Substitute.For<ITransaction>();
        users.BeginTransactionAsync().Returns(transaction);

        var newUser = new PersonCreation
        {
            Name = "John",
            Surname = "Doe",
            UserName = null,
            Password = "password123",
            Types = [UserType.User]
        };

        users.InsertPerson(newUser).Returns(1L);

        await Assert.ThrowsAsync<ArgumentException>(async () => await service.CreateUserAsync(newUser, 1L));
    }

    [Fact]
    public async Task CreateUserAsync_ThrowsArgumentException_WhenPasswordIsNull()
    {
        var newUser = new PersonCreation
        {
            Name = "John",
            Surname = "Doe",
            UserName = "johndoe",
            Password = null,
            Types = [UserType.User]
        };

        users.InsertPerson(newUser).Returns(1L);

        await Assert.ThrowsAsync<ArgumentException>(async () => await service.CreateUserAsync(newUser, 1L));
    }
}
