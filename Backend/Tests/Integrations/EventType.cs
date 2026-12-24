using Microsoft.AspNetCore.Mvc.Testing;

namespace Tests.Integrations;

[Collection("Postgres")]
public class PostgresEventType(WebApplicationFactory<Program> factory, PostgresFixture fixture) : EventType(factory, fixture);

[Collection("SqlLite")]
public class SqlLiteEventType(WebApplicationFactory<Program> factory, SqlLiteFixture fixture) : EventType(factory, fixture);

public abstract class EventType(WebApplicationFactory<Program> factory, IDatabaseFixture fixture) : IntegrationTest(factory, fixture)
{
    const string groupsUrl = "/api/events/type";

    [Fact]
    public async Task CreateType()
    {
        // create the first user (should allow)
        var client = await ClientAsync();
        await ConnectAsync(client);

        var response = await client.PostAsJsonAsync(groupsUrl, new Helse.Models.Events.CreateEventType
        {
            Name = "test",
            Description = "test description",
            GroupId = 1,
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(long.TryParse(text, out var id), $"Return text was not the id: {text}");
        Assert.True(id > 0);
    }
}