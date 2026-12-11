using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Helse.Api.Configuration;
using Helse.Api.Helpers.Auth;
using Helse.Api.Logic;
using Helse.Models;
using Helse.Models.Persons;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Tests.Integrations;

public abstract class IntegrationTest : IClassFixture<WebApplicationFactory<Program>>
{
    private const string TestIssuer = "https://tests.helse.local/";
    private const string TestAudience = "https://tests.helse.local/";
    private const string TestKey = "integration-test-key";

    protected const string personUrl = "/api/person";
    protected const string statusUrl = "/api/status";
    protected const string authUrl = "/api/auth";
    private readonly WebApplicationFactory<Program> factory;
    private readonly DatabaseFixture fixture;

    protected readonly JsonSerializerOptions options;

    protected IntegrationTest(WebApplicationFactory<Program> factory, DatabaseFixture fixture)
    {
        this.factory = factory;
        this.fixture = fixture;
        options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        };
        options.Converters.Add(new JsonStringEnumConverter());
    }

    public async Task<HttpClient> ClientAsync()
    {
        var connection = await fixture.GetTempDB();
        return factory
                 .WithWebHostBuilder(builder =>
                    builder.ConfigureTestServices(services =>
                    {
                        services.Configure<DatabaseConfig>(database =>
                        {
                            database.Postgres = connection;
                            database.Sqlite = null;
                        });

                        var tokenKey = AuthLogic.GenerateKey(TestKey);
                        services.RemoveAll<TokenConfig>();
                        services.AddSingleton(new TokenConfig(TestIssuer, TestAudience, tokenKey)
                        {
                            Validity = 60,
                            RefreshValidity = 60,
                            KeepAliveRefreshValidity = 60,
                        });
                        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
                        {
                            options.TokenValidationParameters.ValidIssuer = TestIssuer;
                            options.TokenValidationParameters.ValidAudience = TestAudience;
                            options.TokenValidationParameters.IssuerSigningKey = tokenKey;
                        });

                        var db = services.Single(d => d.ServiceType == typeof(DataConnection));
                        services.Remove(db);
                        // Keep the API connection pointed at this test's PostgreSQL database.
                        services.AddSingleton(new DataConnection(new DataOptions().UsePostgreSQL(connection, LinqToDB.DataProvider.PostgreSQL.PostgreSQLVersion.v15, (x) => new()
                        {
                            IdentifierQuoteMode = LinqToDB.DataProvider.PostgreSQL.PostgreSQLIdentifierQuoteMode.None
                        })));
                    }))
                 .CreateClient();
    }

    public async Task<(PersonCreation User, string Token)> ConnectAsync(HttpClient client)
    {
        var admin = new PersonCreation
        {
            Types = [UserType.Admin, UserType.User],
            Password = "password",
            UserName = "admin",
            Name = "DisplayName",
        };
        await client.PostAsJsonAsync(personUrl, admin, cancellationToken: TestContext.Current.CancellationToken);

        var auth = await client.PostAsJsonAsync(authUrl, new Connection(admin.UserName, admin.Password, null, null), cancellationToken: TestContext.Current.CancellationToken);

        var authResponse = await auth.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        var token = JsonSerializer.Deserialize<ConnectionResponse>(authResponse, options);
        client.DefaultRequestHeaders.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token?.AccessToken);

        return (admin, token?.RefreshToken ?? throw new InvalidDataException());
    }
}
