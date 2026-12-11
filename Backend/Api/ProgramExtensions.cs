using Helse.Api.Configuration;
using LinqToDB.Data;
using LinqToDB.Extensions.DependencyInjection;
using LinqToDB.Mapping;
using Microsoft.Extensions.Options;
using LinqToDB;
using LinqToDB.Extensions.Logging;
using Helse.Api.Data.Helpers;

namespace Helse.Api;

public static class ProgramExtensions
{
    public static void AddDatabase(this WebApplicationBuilder builder)
    {
        builder.Services.AddLinqToDBContext<DataConnection>((provider, options) =>
        {
            var settings = provider.GetRequiredService<IOptions<DatabaseConfig>>().Value;
            var mapper = new MappingSchema();
            mapper.SetConverter<DateTime, DateTime>(x => DateTime.SpecifyKind(x, DateTimeKind.Utc));

            if (settings.DatabaseType == DatabaseProvider.Sqlite)
            {
                return options
                    .UseSQLite(settings.Sqlite.GetSqliteConnectionString())
                    .UseDefaultLogging(provider)
                    .UseMappingSchema(mapper.GetSqliteMappingSchema());
            }

            return options
                .UsePostgreSQL(settings.Postgres, LinqToDB.DataProvider.PostgreSQL.PostgreSQLVersion.v15, _ => new()
                {
                    IdentifierQuoteMode = LinqToDB.DataProvider.PostgreSQL.PostgreSQLIdentifierQuoteMode.None
                })
                .UseDefaultLogging(provider)
                .UseMappingSchema(mapper);
        });
    }
}
