using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("FluentHelper.EntityFrameworkCore.Tests")]
namespace FluentHelper.EntityFrameworkCore.Common
{
    internal class EfDbModel : DbContext
    {
        private readonly ILogger _logger;
        private readonly IDbConfig _dbConfig;
        private readonly IEnumerable<IDbMap> _mappings;

        internal int MappingsLength => _mappings.Count();

        public EfDbModel(ILoggerFactory loggerFactory, IDbConfig dbConfig, IEnumerable<IDbMap> mappings)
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

        internal void Configure(DbContextOptionsBuilder optionsBuilder)
        {
            if (!optionsBuilder.IsConfigured)
            {
                if (_dbConfig.DbProvider == null)
                    throw new InvalidOperationException("Unspecified DbProvider");

                if (_dbConfig.DbConfiguration != null)
                    _dbConfig.DbConfiguration!(optionsBuilder);

                _dbConfig.DbProvider!(optionsBuilder);

                ConfigureLogging(optionsBuilder);
                ConfigureBehaviours(optionsBuilder);
            }
        }

        internal void CreateModel(ModelBuilder modelBuilder)
        {
            foreach (IDbMap mapInstance in _mappings)
            {
                mapInstance.SetModelBuilder(modelBuilder);
                mapInstance.Map();
            }
        }

        private void ConfigureLogging(DbContextOptionsBuilder optionsBuilder)
        {
            optionsBuilder.LogTo((e, l) => true, eventData =>
            {
                if (_dbConfig.LogAction != null)
                    _dbConfig.LogAction(eventData.LogLevel, eventData.EventId, eventData.ToString());
                else if (_logger.IsEnabled(eventData.LogLevel))
                    _logger.Log(eventData.LogLevel, eventData.ToString());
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
