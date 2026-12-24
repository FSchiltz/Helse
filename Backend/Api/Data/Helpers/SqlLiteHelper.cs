using Helse.Api.Data.Models.Common;
using Helse.Api.Data.Models.File;
using Helse.Api.Data.Models.Health;
using Helse.Api.Data.Models.Persons;
using LinqToDB.Mapping;
using Microsoft.Data.Sqlite;

namespace Helse.Api.Data.Helpers;

public static class SqliteHelper
{
    public static MappingSchema GetSqliteMappingSchema(this MappingSchema mapper)
    {
        var mappings = new FluentMappingBuilder(mapper);
        mappings.Entity<Person>().HasSchemaName(string.Empty);
        mappings.Entity<User>().HasSchemaName(string.Empty);
        mappings.Entity<Address>().HasSchemaName(string.Empty);
        mappings.Entity<Metric>().HasSchemaName(string.Empty);
        mappings.Entity<MetricType>().HasSchemaName(string.Empty)
            .Property(e => e.TimeDifference)
            .HasConversion<string?>(
                ts => ts == null ? null : ts.Value.ToString(),
                s => string.IsNullOrEmpty(s) ? null : TimeSpan.Parse(s),
                handlesNulls: true); 
        mappings.Entity<MetricGroup>().HasSchemaName(string.Empty);
        mappings.Entity<Settings>().HasSchemaName(string.Empty).HasTableName("PersonSettings");
        mappings.Entity<Data.Models.Admin.Settings>().HasSchemaName(string.Empty);
        mappings.Entity<Right>().HasSchemaName(string.Empty);
        mappings.Entity<Settings>().HasSchemaName(string.Empty).HasTableName("PersonSettings");
        mappings.Entity<Sessions>().HasSchemaName(string.Empty);
        mappings.Entity<OauthUser>().HasSchemaName(string.Empty);
        mappings.Entity<Event>().HasSchemaName(string.Empty);
        mappings.Entity<EventType>().HasSchemaName(string.Empty)
            .Property(e => e.TimeDifference)
            .HasConversion<string?>(
                ts => ts == null ? null : ts.Value.ToString(),
                s => string.IsNullOrEmpty(s) ? null : TimeSpan.Parse(s),
                handlesNulls: true);
        mappings.Entity<Prescription>().HasSchemaName(string.Empty);
        mappings.Entity<Files>().HasSchemaName(string.Empty);
        mappings.Entity<MetricFiles>().HasSchemaName(string.Empty);
        mappings.Entity<EventFiles>().HasSchemaName(string.Empty);
        mappings.Entity<Units>().HasSchemaName(string.Empty);
        mappings.Build();

        return mapper;
    }

    internal static string GetSqliteConnectionString(this string sqlite)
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

}