using Helse.Api.Data;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Tests.Unit.Data;

[Collection("Database collection")]
public class EventContextTests(DatabaseFixture fixture) : ContextTests(fixture)
{
    [Fact]
    public async Task GetEventTypes_ReturnsEmpty_WhenNoneExist()
    {
        // Arrange
        await using var db = await GetDb();
        var context = new EventRepo(db, _interceptor);

        // Act
        var result = await context.GetEventTypes(false);

        // Assert
        Assert.NotNull(result);
        Assert.Empty(result);
    }

    [Fact]
    public async Task GetEventTypes_ReturnsEventTypes_WhenExist()
    {
        // Arrange
        await using var db = await GetDb();
        await db.GetTable<EventType>().InsertAsync(() => new EventType
        {
            Name = "Type1",
            Description = "First type",
            StandAlone = true,
            UserEditable = true,
            Visible = true,
            GroupId = 1
        }, token: TestContext.Current.CancellationToken);

        await db.GetTable<EventType>().InsertAsync(() => new EventType
        {
            Name = "Type2",
            Description = "Second type",
            StandAlone = true,
            UserEditable = true,
            Visible = true,
            GroupId = 1
        }, token: TestContext.Current.CancellationToken);

        var context = new EventRepo(db, _interceptor);

        // Act
        var result = await context.GetEventTypes(false);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(2, result.Length);
    }

    [Fact]
    public async Task GetEvent_ReturnsNull_WhenNotFound()
    {
        // Arrange
        await using var db = await GetDb();
        var context = new EventRepo(db, _interceptor);

        // Act
        var result = await context.GetEvent(999);

        // Assert
        Assert.Null(result);
    }

    [Fact]
    public async Task GetEvent_ReturnsEvent_WhenFound()
    {
        await using var db = await GetDb();
        var person = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Identifier = "",
            Name = "",
            Created = DateTime.Now,
        }, token: TestContext.Current.CancellationToken);

        var user = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            Identifier = "",
            Password = "",
            PersonId = person,
            Created = DateTime.Now,
            Type = 1,
        }, token: TestContext.Current.CancellationToken);

        var id = (long)await db.GetTable<Event>().InsertWithIdentityAsync(() => new Event
        {
            PersonId = person,
            UserId = user,
            Type = 1,
            Start = DateTime.UtcNow,
            Stop = DateTime.UtcNow.AddHours(1),
            Valid = true,
            SourceId = string.Empty,
            NotificationSent = false,
            Created = DateTime.Now,
            Source = 0,
        }, token: TestContext.Current.CancellationToken);

        var context = new EventRepo(db, _interceptor);

        // Act
        var result = await context.GetEvent(id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(1, result.PersonId);
        Assert.True(result.Valid);
    }

    [Fact]
    public async Task InsertEvent()
    {
        // Arrange
        await using var db = await GetDb();
        var person = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Identifier = "person",
            Name = "Person",
            Created = DateTime.UtcNow,
        }, token: TestContext.Current.CancellationToken);

        var user = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            Identifier = "user",
            Password = "pwd",
            PersonId = person,
            Created = DateTime.UtcNow,
            Type = 1,
        }, token: TestContext.Current.CancellationToken);

        var start = DateTime.UtcNow;
        var stop = start.AddHours(1);

        var model = new Helse.Models.Events.CreateEvent
        {
            Type = 5,
            Description = "Test event",
            Start = start,
            Stop = stop,
            Tag = "tag",
            SourceId = "source-id",
        };

        var context = new EventRepo(db, _interceptor);

        // Act
        await context.Insert(model, person, user);

        // Assert
        var evt = await db.GetTable<Event>()
            .OrderByDescending(x => x.Id)
            .FirstAsync(token: TestContext.Current.CancellationToken);

        Assert.Equal(person, evt.PersonId);
        Assert.Equal(user, evt.UserId);
        Assert.Equal(model.Type, evt.Type);
        Assert.Equal(model.Description, evt.Description);
        Assert.Equal(model.Start.Truncate(), evt.Start);
        Assert.Equal(model.Stop.Truncate(), evt.Stop);
        Assert.Equal(model.Tag, evt.Tag);
        Assert.Equal(model.SourceId, evt.SourceId);
    }

    [Fact]
    public async Task InsertEventType()
    {
        // Arrange
        await using var db = await GetDb();
        var model = new Helse.Models.Events.CreateEventType
        {
            Name = "Medication",
            Description = "Medication event",
            StandAlone = true,
            Visible = true,
            TimeDifference = TimeSpan.Zero,
            GroupId = 1,
        };

        var context = new EventRepo(db, _interceptor);

        // Act
        await context.Insert(model);

        // Assert
        var eventType = await db.GetTable<EventType>()
            .OrderByDescending(x => x.Id)
            .FirstAsync(token: TestContext.Current.CancellationToken);

        Assert.Equal(model.Name, eventType.Name);
        Assert.Equal(model.Description, eventType.Description);
        Assert.Equal(model.StandAlone, eventType.StandAlone);
        Assert.Equal(model.Visible, eventType.Visible);
        Assert.Equal(model.TimeDifference, eventType.TimeDifference);

        Assert.True(eventType.UserEditable);
    }

    [Fact]
    public async Task UpdateEventType()
    {
        // Arrange
        await using var db = await GetDb();
        var groupId = (long)await db.GetTable<MetricGroup>()
          .InsertWithIdentityAsync(() => new MetricGroup
          {
              Name = "Group",
              Description = "",
              ShowOnDashboard = true,
              ShowTitle = true,
          }, token: TestContext.Current.CancellationToken);

        var id = (long)await db.GetTable<EventType>().InsertWithIdentityAsync(() => new EventType
        {
            Name = "Old",
            Description = "Old Description",
            StandAlone = true,
            UserEditable = true,
            Visible = true,
            GroupId = groupId,
        }, token: TestContext.Current.CancellationToken);

        var context = new EventRepo(db, _interceptor);

        var update = new Helse.Models.Events.UpdateEventType
        {
            Id = id,
            Name = "New",
            Description = "New Description",
            Visible = false,
            TimeDifference = TimeSpan.Zero,
            GroupId = groupId,
        };

        // Act
        await context.Update(update);

        // Assert
        var result = await db.GetTable<EventType>()
            .FirstAsync(x => x.Id == id, token: TestContext.Current.CancellationToken);

        Assert.Equal("New", result.Name);
        Assert.Equal("New Description", result.Description);
        Assert.False(result.Visible);
        Assert.Equal(TimeSpan.Zero, result.TimeDifference);
        Assert.Equal(groupId, result.GroupId);
    }

    [Fact]
    public async Task UpdateEvent_UpdatesEvent()
    {
        // Arrange
        await using var db = await GetDb();
        var person = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Identifier = "",
            Name = "",
            Created = DateTime.UtcNow,
        }, token: TestContext.Current.CancellationToken);

        var user = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            Identifier = "",
            Password = "",
            PersonId = person,
            Created = DateTime.UtcNow,
            Type = 1,
        }, token: TestContext.Current.CancellationToken);

        var id = (long)await db.GetTable<Event>().InsertWithIdentityAsync(() => new Event
        {
            PersonId = person,
            UserId = user,
            Type = 1,
            Start = DateTime.UtcNow,
            Stop = DateTime.UtcNow.AddHours(1),
            Valid = true,
            Source = 0,
            SourceId = "old",
            NotificationSent = false,
            Created = DateTime.UtcNow,
        }, token: TestContext.Current.CancellationToken);

        var context = new EventRepo(db, _interceptor);

        var update = new Helse.Models.Events.UpdateEvent
        {
            Id = id,
            Start = DateTime.UtcNow.AddDays(1),
            Stop = DateTime.UtcNow.AddDays(1).AddHours(2),
            Description = "Updated event",
            Tag = "Updated",
            NotificationTime = DateTime.UtcNow.AddHours(12),
            SourceId = "new-source",
            Type = 1,
        };

        // Act
        await context.Update(update);

        // Assert
        var result = await db.GetTable<Event>()
            .FirstAsync(x => x.Id == id, token: TestContext.Current.CancellationToken);

        Assert.Equal(update.Start.Truncate(), result.Start);
        Assert.Equal(update.Stop.Truncate(), result.Stop);
        Assert.Equal(update.Description, result.Description);
        Assert.Equal(update.Tag, result.Tag);
        Assert.Equal(update.NotificationTime?.Truncate(), result.NotificationTime);
        Assert.Equal(update.SourceId, result.SourceId);
    }

    [Fact]
    public async Task EventAuditHistory_DoesNotRecordCreationOrNoOp_AndHasBoundedPerformanceAndGrowth()
    {
        await using var db = await GetDb();
        await ApplyAuditHistoryMigration(db);

        var personId = (long)await db.GetTable<Person>().InsertWithIdentityAsync(() => new Person
        {
            Identifier = $"audit-person-{Guid.NewGuid():N}",
            Name = "Audit performance test",
            Created = DateTime.UtcNow,
        }, token: TestContext.Current.CancellationToken);

        var userId = (long)await db.GetTable<User>().InsertWithIdentityAsync(() => new User
        {
            Identifier = $"audit-user-{Guid.NewGuid():N}",
            Password = "test",
            PersonId = personId,
            Created = DateTime.UtcNow,
            Type = 1,
        }, token: TestContext.Current.CancellationToken);

        var eventId = (long)await db.GetTable<Event>().InsertWithIdentityAsync(() => new Event
        {
            PersonId = personId,
            UserId = userId,
            Type = 1,
            Description = "initial",
            Start = DateTime.UtcNow,
            Stop = DateTime.UtcNow.AddHours(1),
            Valid = true,
            NotificationSent = false,
            Created = DateTime.UtcNow,
            Source = 0,
            SourceId = "audit-performance-test",
        }, token: TestContext.Current.CancellationToken);

        await AssertAuditWritePerformanceAsync(
            db,
            "health.event_history",
            "health.event",
            "event_history_trigger",
            async i => await db.ExecuteAsync($"UPDATE health.event SET description = 'event-{i}' WHERE id = {eventId}"),
            async () => await db.ExecuteAsync($"UPDATE health.event SET description = description WHERE id = {eventId}"));
    }
}
