using Microsoft.AspNetCore.Mvc.Testing;

namespace Tests.Integrations;

[Collection("Postgres")]
public class PostgresMetricGroup(WebApplicationFactory<Program> factory, PostgresFixture fixture) : MetricGroup(factory, fixture);

[Collection("SqlLite")]
public class SqliteMetricGroup(WebApplicationFactory<Program> factory, SqlLiteFixture fixture) : MetricGroup(factory, fixture);

public abstract class MetricGroup(WebApplicationFactory<Program> factory, IDatabaseFixture fixture) : IntegrationTest(factory, fixture)
{
    const string groupsUrl = "/api/metrics/groups";

    [Fact]
    public async Task CreateGroup()
    {
        // create the first user (should allow)
        var client = await ClientAsync();
        await ConnectAsync(client);

        var response = await client.PostAsJsonAsync(groupsUrl, new Helse.Models.Metrics.CreateGroup
        {
            Name = "test",
            Description = "test description",
            ShowOnDashboard = true,
            ShowTitle = true,
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(long.TryParse(text, out var id), $"Return text was not the id: {text}");
        Assert.True(id > 0);
    }
}
