using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace FluentHelper.EntityFrameworkCore.Common
{
    public sealed class EfDbConfigBuilder
    {
        private Action<DbContextOptionsBuilder>? _dbConfiguration;
        private Action<DbContextOptionsBuilder>? _dbProvider;
        private Action<LogLevel, EventId, string>? _logAction;
        private Action<DbContextOptionsBuilder>? _lazyLoadingProxiesBehaviour;
        private Action<WarningsConfigurationBuilder>? _warningsConfigurationBuilderAction;
        private bool _enableDetailedErrors;
        private bool _enableSensitiveDataLogging;
        private readonly List<Assembly> _mappingAssemblies;
        private Assembly? _migrationsAssembly;
        private Action<ModelConfigurationBuilder>? _conventionsConfiguration;
        private Action<ModelBuilder>? _modelConfiguration;

        public EfDbConfigBuilder()
        {
            _dbConfiguration = null;
            _dbProvider = null;
            _logAction = null;
            _lazyLoadingProxiesBehaviour = null;
            _warningsConfigurationBuilderAction = null;
            _enableDetailedErrors = false;
            _enableSensitiveDataLogging = false;
            _mappingAssemblies = [];
            _migrationsAssembly = null;
            _conventionsConfiguration = null;
            _modelConfiguration = null;
        }

        /// <summary>
        /// Set specific custom configuration for the database
        /// </summary>
        /// <param name="dbConfiguration"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithDbConfiguration(Action<DbContextOptionsBuilder> dbConfiguration)
        {
            _dbConfiguration = dbConfiguration;
            return this;
        }

        /// <summary>
        /// Set the DbProvider to be used
        /// </summary>
        /// <param name="dbProvider"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithDbProvider(Action<DbContextOptionsBuilder> dbProvider)
        {
            _dbProvider = dbProvider;
            return this;
        }

        /// <summary>
        /// Enable LazyLoadingProxies
        /// </summary>
        /// <param name="lazyLoadingProxiesOptionsAction"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithLazyLoadingProxies(Action<LazyLoadingProxiesOptionsBuilder>? lazyLoadingProxiesOptionsAction = null)
        {
            _lazyLoadingProxiesBehaviour = lazyLoadingProxiesOptionsAction != null ? optionsBuilder => optionsBuilder.UseLazyLoadingProxies(lazyLoadingProxiesOptionsAction) : optionsBuilder => optionsBuilder.UseLazyLoadingProxies();
            return this;
        }

        /// <summary>
        /// Configure warnings behaviour
        /// </summary>
        /// <param name="warningsConfigurationBuilderAction"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithWarningsConfiguration(Action<WarningsConfigurationBuilder>? warningsConfigurationBuilderAction = null)
        {
            _warningsConfigurationBuilderAction = warningsConfigurationBuilderAction;
            return this;
        }

        /// <summary>
        /// Add all the mappings extending 'EfDbMap<T>' found on the assembly where the specified 'T' type is found. Throws if the 'T' type is not found
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public EfDbConfigBuilder WithMappingFromAssemblyOf<T>()
        {
            Assembly mappingAssembly = Assembly.GetAssembly(typeof(T)) ?? throw new ArgumentException($"Could not find assembly with {typeof(T).Name}");

            _mappingAssemblies.Add(mappingAssembly);
            return this;
        }

        /// <summary>
        /// Configure conventions applied to the whole model before the mappings, e.g. a default length for every string property:
        /// WithConventions(c =&gt; c.Properties&lt;string&gt;().HaveMaxLength(200)).
        /// Can be called more than once: the configurations are applied in order
        /// </summary>
        /// <param name="conventionsConfiguration"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public EfDbConfigBuilder WithConventions(Action<ModelConfigurationBuilder> conventionsConfiguration)
        {
            ArgumentNullException.ThrowIfNull(conventionsConfiguration);

            _conventionsConfiguration += conventionsConfiguration;
            return this;
        }

        /// <summary>
        /// Configure the model after all the mappings have been applied, e.g. a default schema, sequences or database functions:
        /// WithModelConfiguration(m =&gt; m.HasDefaultSchema("app")).
        /// It runs after the mappings, so it can complete or override them. Can be called more than once: the configurations are applied in order
        /// </summary>
        /// <param name="modelConfiguration"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public EfDbConfigBuilder WithModelConfiguration(Action<ModelBuilder> modelConfiguration)
        {
            ArgumentNullException.ThrowIfNull(modelConfiguration);

            _modelConfiguration += modelConfiguration;
            return this;
        }

        /// <summary>
        /// Set the assembly that contains (or will contain) the EntityFramework migrations, using the assembly where the specified 'T' type is found.
        /// Required to apply migrations at runtime. Throws if the 'T' type is not found
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        /// <exception cref="ArgumentException"></exception>
        public EfDbConfigBuilder WithMigrationsAssemblyOf<T>()
        {
            Assembly migrationsAssembly = Assembly.GetAssembly(typeof(T)) ?? throw new ArgumentException($"Could not find assembly with {typeof(T).Name}");

            return WithMigrationsAssembly(migrationsAssembly);
        }

        /// <summary>
        /// Set the assembly that contains (or will contain) the EntityFramework migrations.
        /// Required to apply migrations at runtime
        /// </summary>
        /// <param name="migrationsAssembly"></param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public EfDbConfigBuilder WithMigrationsAssembly(Assembly migrationsAssembly)
        {
            _migrationsAssembly = migrationsAssembly ?? throw new ArgumentNullException(nameof(migrationsAssembly));
            return this;
        }

        /// <summary>
        /// Set a detailed errors to true or false
        /// </summary>
        /// <param name="enableDetailedErrors"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithDetailedErrors(bool enableDetailedErrors = true)
        {
            _enableDetailedErrors = enableDetailedErrors;
            return this;
        }

        /// <summary>
        /// Set a sensitive data logging to true or false
        /// </summary>
        /// <param name="enableSensitiveDataLogging"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithSensitiveDataLogging(bool enableSensitiveDataLogging = true)
        {
            _enableSensitiveDataLogging = enableSensitiveDataLogging;
            return this;
        }

        /// <summary>
        /// Set a function to be called for internal logging
        /// </summary>
        /// <param name="logAction"></param>
        /// <returns></returns>
        public EfDbConfigBuilder WithLogAction(Action<LogLevel, EventId, string> logAction)
        {
            _logAction = logAction;
            return this;
        }

        /// <summary>
        /// Build the IDbConfig object with current set configurations
        /// </summary>
        /// <returns></returns>
        public IDbConfig Build()
        {
            return new DbConfig
            {
                DbConfiguration = _dbConfiguration,
                DbProvider = _dbProvider,
                LogAction = _logAction,
                EnableDetailedErrors = _enableDetailedErrors,
                EnableSensitiveDataLogging = _enableSensitiveDataLogging,
                LazyLoadingProxiesBehaviour = _lazyLoadingProxiesBehaviour,
                WarningsConfigurationBuilderAction = _warningsConfigurationBuilderAction,
                MappingAssemblies = _mappingAssemblies,
                MigrationsAssembly = _migrationsAssembly,
                ConventionsConfiguration = _conventionsConfiguration,
                ModelConfiguration = _modelConfiguration
            };
        }
    }
}
