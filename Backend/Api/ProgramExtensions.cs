using Helse.Api.Configuration;
using Helse.Api.Data.Models.Common;
using Helse.Api.Data.Models.File;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using LinqToDB.Data;
using LinqToDB.Extensions.DependencyInjection;
using LinqToDB.Mapping;
using Microsoft.Extensions.Options;
using LinqToDB;
using LinqToDB.Extensions.Logging;
using Microsoft.Data.Sqlite;

namespace Helse.Api;

public static class ProgramExtensions
{
    public static void AddDatabase(this WebApplicationBuilder builder)
    {
        builder.Services.AddLinqToDBContext<DataConnection>((provider, options) =>
        {
            var settings = provider.GetRequiredService<IOptions<DatabaseConfig>>().Value.GetSettings();
            var mapper = CreateMappingSchema(settings.Provider);

            if (settings.Provider == DatabaseProvider.Sqlite)
            {
                return options
                    .UseSQLite(GetSqliteConnectionString(settings.ConnectionString))
                    .UseDefaultLogging(provider)
                    .UseMappingSchema(mapper);
            }

            return options
                .UsePostgreSQL(settings.ConnectionString, LinqToDB.DataProvider.PostgreSQL.PostgreSQLVersion.v15, _ => new()
                {
                    IdentifierQuoteMode = LinqToDB.DataProvider.PostgreSQL.PostgreSQLIdentifierQuoteMode.None
                })
                .UseDefaultLogging(provider)
                .UseMappingSchema(mapper);
        });
    }

    internal static string GetSqliteConnectionString(string sqlite)
    {
        if (!string.IsNullOrWhiteSpace(sqlite))
        {
            return sqlite;
        }

        var databaseDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(databaseDirectory))
        {
            databaseDirectory = Environment.GetEnvironmentVariable("XDG_DATA_HOME");
        }

        if (string.IsNullOrWhiteSpace(databaseDirectory))
        {
            var homeDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrWhiteSpace(homeDirectory))
            {
                databaseDirectory = Path.Combine(homeDirectory, ".local", "share");
            }
        }

        if (string.IsNullOrWhiteSpace(databaseDirectory))
        {
            databaseDirectory = Path.Combine(Path.GetTempPath(), "Helse");
        }

        databaseDirectory = Path.Combine(databaseDirectory, "Helse");
        Directory.CreateDirectory(databaseDirectory);

        return new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(databaseDirectory, "helse.db"),
            ForeignKeys = true,
        }.ToString();
    }

    internal static MappingSchema CreateMappingSchema(DatabaseProvider provider)
    {
        var mapper = new MappingSchema();
        mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

        if (provider == DatabaseProvider.Sqlite)
        {
            var mappings = new FluentMappingBuilder(mapper);
            mappings.Entity<Person>().HasSchemaName(string.Empty);
            mappings.Entity<User>().HasSchemaName(string.Empty);
            mappings.Entity<Right>().HasSchemaName(string.Empty);
            mappings.Entity<Address>().HasSchemaName(string.Empty);
            mappings.Entity<Helse.Api.Data.Models.Persons.Settings>().HasSchemaName(string.Empty).HasTableName("PersonSettings");
            mappings.Entity<Sessions>().HasSchemaName(string.Empty);
            mappings.Entity<OauthUser>().HasSchemaName(string.Empty);
            mappings.Entity<Event>().HasSchemaName(string.Empty);
            mappings.Entity<EventType>().HasSchemaName(string.Empty);
            mappings.Entity<Metric>().HasSchemaName(string.Empty);
            mappings.Entity<MetricType>().HasSchemaName(string.Empty);
            mappings.Entity<MetricGroup>().HasSchemaName(string.Empty);
            mappings.Entity<Prescription>().HasSchemaName(string.Empty);
            mappings.Entity<Files>().HasSchemaName(string.Empty);
            mappings.Entity<MetricFiles>().HasSchemaName(string.Empty);
            mappings.Entity<EventFiles>().HasSchemaName(string.Empty);
            mappings.Entity<Helse.Api.Data.Models.Admin.Settings>().HasSchemaName(string.Empty);
            mappings.Entity<Units>().HasSchemaName(string.Empty);
            mappings.Build();
        }

        return mapper;
    }
}