using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore.Design;
using Microsoft.Extensions.Logging.Abstractions;

namespace FluentHelper.EntityFrameworkCore.Common
{
    /// <summary>
    /// Base class to let the EntityFramework tools ('dotnet ef migrations add', 'dotnet ef database update', ...) create the FluentHelper context at design time.
    /// Extend it in the project that will contain the migrations and implement 'Configure' with the same configuration used by the application.
    /// If no migrations assembly is specified in 'Configure', the assembly of the class extending this factory is used.
    /// Mappings are created with their parameterless constructor.
    /// </summary>
    public abstract class EfDbDesignTimeContextFactory : IDesignTimeDbContextFactory<EfDbModel>
    {
        /// <summary>
        /// Configure the context exactly as it is done in the application (provider, connectionstring, mappings...)
        /// </summary>
        /// <param name="dbConfigBuilder"></param>
        /// <param name="args">The arguments passed to the tool after '--' (e.g. 'dotnet ef migrations add Name -- myArgument')</param>
        protected abstract void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args);

        public EfDbModel CreateDbContext(string[] args)
        {
            EfDbConfigBuilder dbConfigBuilder = new EfDbConfigBuilder()
                .WithMigrationsAssembly(GetType().Assembly);

            Configure(dbConfigBuilder, args);

            IDbConfig dbConfig = dbConfigBuilder.Build();
            return new EfDbModel(NullLoggerFactory.Instance, dbConfig, EfDbMapLocator.CreateMaps(dbConfig.MappingAssemblies));
        }
    }
}
