using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Examples.Mappings;
using FluentHelper.EntityFrameworkCore.PostgreSql;
using System;

namespace FluentHelper.EntityFrameworkCore.Examples.Migrations
{
    /// <summary>
    /// Used by the 'dotnet ef' tools to create the context. It must configure the context like the application does
    /// (see the Runner project). The migrations are generated in this assembly because it contains this factory.
    ///
    /// Migrations are provider specific: the ones in this project are for PostgreSql.
    ///
    /// Usage (from this project folder):
    ///   dotnet ef migrations add MigrationName --context EfDbModel
    ///   dotnet ef database update --context EfDbModel
    ///   dotnet ef database update --context EfDbModel -- "your connection string"
    /// </summary>
    public class ExampleDesignTimeContextFactory : EfDbDesignTimeContextFactory
    {
        private const string DefaultConnectionString = "Server=127.0.0.1;Port=5432;Database=FluentHelperExample;Username=fluenthelperexample;Password=fhe2k23!;";

        protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
        {
            // Generating a migration does not need a database, the connection string is used only by 'database update'.
            // Order: first argument after '--', then environment variable, then the same default of the Runner's appsettings.json
            string connectionString = args.Length > 0
                ? args[0]
                : Environment.GetEnvironmentVariable("FLUENTHELPER_EXAMPLE_CONNECTIONSTRING") ?? DefaultConnectionString;

            dbConfigBuilder
                .WithPostgreSqlProvider(connectionString)
                .WithMappingFromAssemblyOf<TestDataMap>();
        }
    }
}
