using Microsoft.AspNetCore.Mvc.Testing;

namespace Tests.Integrations;

[Collection("Postgres")]
public class PostgresMetricType(WebApplicationFactory<Program> factory, PostgresFixture fixture) : MetricType(factory, fixture);

[Collection("SqlLite")]
public class SqliteMetricType(WebApplicationFactory<Program> factory, SqlLiteFixture fixture) : MetricType(factory, fixture);

public abstract class MetricType(WebApplicationFactory<Program> factory, IDatabaseFixture fixture) : IntegrationTest(factory, fixture)
{
    const string groupsUrl = "/api/metrics/type";

    [Fact]
    public async Task CreateType()
    {
        // create the first user (should allow)
        var client = await ClientAsync();
        await ConnectAsync(client);

        var response = await client.PostAsJsonAsync(groupsUrl, new Helse.Models.Metrics.CreateMetricType
        {
            Name = "test",
            Description = "test description",
            ShowOnDashboard = true,
            GroupId = 1,
            Unit = 1,
        }, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(response);
        Assert.Equal(System.Net.HttpStatusCode.Created, response.StatusCode);

        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(long.TryParse(text, out var id), $"Return text was not the id: {text}");
        Assert.True(id > 0);
    }
}