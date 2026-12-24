using Helse.Api.Data;
using Helse.Api.Data.Models.Persons;
using LinqToDB;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace Tests.Unit.Data;

[Collection("Postgres")]
public class PostgresUserContextTests(PostgresFixture fixture) : UserContextTests(fixture);

[Collection("SqlLite")]
public class SqlLiteUserContextTests(SqlLiteFixture fixture) : UserContextTests(fixture);

public abstract class UserContextTests(IDatabaseFixture fixture) : ContextTests(fixture), IDisposable
{
    private readonly ServiceProvider _services = CreateServices();

    private HybridCache Cache => _services.GetRequiredService<HybridCache>();

    public void Dispose() => _services.Dispose();

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddHybridCache();
        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task Count_ReturnsZero_WhenNoUsers()
    {
        // Arrange
        var db = await GetDb();
        var context = new UserRepo(db, _interceptor, Cache);

        // Act
        var count = await context.Count();

        // Assert
        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Count_ReturnsCorrectCount_WhenUsersExist()
    {
        // Arrange
        var db = await GetDb();
        var personId = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "Test",
            Identifier = "test",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        await db.GetTable<User>().InsertAsync(() => new User
        {
            PersonId = personId,
            Identifier = "testuser",
            Password = "hashed",
            Type = 0,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var context = new UserRepo(db, _interceptor, Cache);

        // Act
        var count = await context.Count();

        // Assert
        Assert.Equal(1, count);
    }

    [Fact]
    public async Task Get_ReturnsNull_WhenUserNotFound()
    {
        // Arrange
        var db = await GetDb();
        var context = new UserRepo(db, _interceptor, Cache);

        // Act
        var result = await context.Get("nonexistent");

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task Get_ReturnsUser_WhenUserExists()
    {
        // Arrange
        var db = await GetDb();
        var personId = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "John",
            Identifier = "john",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        await db.GetTable<User>().InsertAsync(() => new User
        {
            PersonId = personId,
            Identifier = "john_user",
            Password = "hashed",
            Type = 1,
            Email = "john@example.com",
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var context = new UserRepo(db, _interceptor, Cache);

        // Act
        var result = await context.Get("john_user");

        // Assert
        Assert.NotNull(result);
        Assert.Equal("john_user", result.Identifier);
    }

    [Fact]
    public async Task HasRightAsync_ReturnsNull_WhenNoRight()
    {
        // Arrange
        var db = await GetDb();
        var person1Id = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "Person1",
            Identifier = "p1",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var person2Id = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "Person2",
            Identifier = "p2",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var userId = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            PersonId = person1Id,
            Identifier = "user",
            Password = "pass",
            Type = 0,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var context = new UserRepo(db, _interceptor, Cache);
        var now = DateTime.UtcNow;

        // Act
        var result = await context.HasRightAsync(userId, person2Id, Helse.Models.Persons.RightType.View, now);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task HasRightAsync_ReturnsRight_WhenRightExists()
    {
        // Arrange
        var db = await GetDb();
        var person1Id = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "Person1",
            Identifier = "p1",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var person2Id = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Name = "Person2",
            Identifier = "p2",
            Birth = DateTime.UtcNow,
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var userId = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            PersonId = person1Id,
            Identifier = "user",
            Password = "pass",
            Type = 0,
            Created = DateTime.Now
        }, token: TestContext.Current.CancellationToken);

        var now = DateTime.UtcNow;
        await db.GetTable<Right>().InsertAsync(() => new Right
        {
            UserId = userId,
            PersonId = person2Id,
            Type = (int)Helse.Models.Persons.RightType.View,
            Start = now.AddHours(-1),
            Stop = now.AddHours(1),
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var context = new UserRepo(db, _interceptor, Cache);

        // Act
        var result = await context.HasRightAsync(userId, person2Id, Helse.Models.Persons.RightType.View, now);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(Helse.Models.Persons.RightType.View, result.Type);
    }
}