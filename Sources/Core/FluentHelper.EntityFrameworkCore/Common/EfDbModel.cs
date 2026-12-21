using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("FluentHelper.EntityFrameworkCore.Tests")]
namespace FluentHelper.EntityFrameworkCore.Common
{
    /// <summary>
    /// The EntityFramework DbContext used by FluentHelper. It is public because EntityFramework migrations
    /// (generated code and 'dotnet ef' tooling) need to reference the context type
    /// </summary>
    public class EfDbModel : DbContext
    {
        internal const string LogMessageTemplate = "{Message}";

        internal IDbConfig DbConfig => _dbConfig;

        private readonly ILogger _logger;
        private readonly IDbConfig _dbConfig;
        private readonly IEnumerable<IDbMap> _mappings;

        internal int MappingsLength => _mappings.Count();

        internal EfDbModel(ILoggerFactory loggerFactory, IDbConfig dbConfig, IEnumerable<IDbMap> mappings)
        {
            _logger = loggerFactory.CreateLogger("FluentHelper.EntityFrameworkCore");
            _dbConfig = dbConfig;
            _mappings = mappings;
        }

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            Configure(optionsBuilder);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            CreateModel(modelBuilder);
        }

        protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
        {
            _dbConfig.ConventionsConfiguration?.Invoke(configurationBuilder);
        }

        internal void Configure(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                if (_dbConfig.DbProvider == null)
                    throw new InvalidOperationException("Unspecified DbProvider");

                if (_dbConfig.DbConfiguration != null)
                    _dbConfig.DbConfiguration(optionsBuilder);

                _dbConfig.DbProvider(optionsBuilder);

                ConfigureMigrations(optionsBuilder);
                ConfigureLogging(optionsBuilder);
                ConfigureBehaviours(optionsBuilder);

                optionsBuilder.ReplaceService<IModelCacheKeyFactory, EfDbModelCacheKeyFactory>();
            }
        }

        internal void CreateModel(ModelBuilder modelBuilder)
        {
            foreach (IDbMap mapInstance in _mappings)
            {
                mapInstance.SetModelBuilder(modelBuilder);
                mapInstance.Map();
            }

            _dbConfig.ModelConfiguration?.Invoke(modelBuilder);
        }

        private void ConfigureMigrations(DbContextOptionsBuilder optionsBuilder)
        {
            if (_dbConfig.MigrationsAssembly == null)
                return;

            // Done here, after the provider has been configured, so it works with any relational provider
            // without requiring provider specific options (UseSqlServer(..., o => o.MigrationsAssembly(...)))
            RelationalOptionsExtension relationalExtension = optionsBuilder.Options.Extensions.OfType<RelationalOptionsExtension>().FirstOrDefault()
                ?? throw new InvalidOperationException("A migrations assembly has been specified but the configured DbProvider is not a relational provider");

            string migrationsAssemblyName = _dbConfig.MigrationsAssembly.GetName().Name!;
            ((IDbContextOptionsBuilderInfrastructure)optionsBuilder).AddOrUpdateExtension(relationalExtension.WithMigrationsAssembly(migrationsAssemblyName));
        }

        private void ConfigureLogging(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.LogTo((e, l) => true, eventData =>
            {
                if (_dbConfig.LogAction != null)
                    _dbConfig.LogAction(eventData.LogLevel, eventData.EventId, eventData.ToString());
                else if (_logger.IsEnabled(eventData.LogLevel))
                    _logger.Log(eventData.LogLevel, eventData.EventId, LogMessageTemplate, eventData.ToString());
            });
        }

        private void ConfigureBehaviours(DbContextOptionsBuilder optionsBuilder)
        {
            if (_dbConfig.EnableDetailedErrors)
                optionsBuilder.EnableDetailedErrors();

            if (_dbConfig.EnableSensitiveDataLogging)
                optionsBuilder.EnableSensitiveDataLogging();

            if (_dbConfig.LazyLoadingProxiesBehaviour != null)
                _dbConfig.LazyLoadingProxiesBehaviour(optionsBuilder);

            if (_dbConfig.WarningsConfigurationBuilderAction != null)
                optionsBuilder.ConfigureWarnings(_dbConfig.WarningsConfigurationBuilderAction);
        }
    }
}
