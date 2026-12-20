using FluentHelper.EntityFrameworkCore.Common;
using Microsoft.EntityFrameworkCore;

namespace FluentHelper.EntityFrameworkCore.Tests.Support
{
    /// <summary>
    /// Design-time factory used to generate the migrations in the 'Migrations' folder:
    /// dotnet ef migrations add Name --context EfDbModel --output-dir Migrations
    /// (the tool needs the Microsoft.EntityFrameworkCore.Design package)
    /// </summary>
    public class TestDesignTimeContextFactory : EfDbDesignTimeContextFactory
    {
        protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
        {
            dbConfigBuilder
                .WithDbProvider(o => o.UseSqlite("Data Source=design-time.db"))
                .WithMappingFromAssemblyOf<TestEntityMap>();
        }
    }
}
