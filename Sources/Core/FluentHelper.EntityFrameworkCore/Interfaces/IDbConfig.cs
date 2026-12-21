using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Reflection;

namespace FluentHelper.EntityFrameworkCore.Interfaces
{
    public interface IDbConfig
    {
        Action<DbContextOptionsBuilder>? DbConfiguration { get; }
        Action<DbContextOptionsBuilder>? DbProvider { get; }
        Action<LogLevel, EventId, string>? LogAction { get; }

        Action<DbContextOptionsBuilder>? LazyLoadingProxiesBehaviour { get; }
        Action<WarningsConfigurationBuilder>? WarningsConfigurationBuilderAction { get; }

        bool EnableDetailedErrors { get; }
        bool EnableSensitiveDataLogging { get; }

        List<Assembly> MappingAssemblies { get; }

        Assembly? MigrationsAssembly { get; }

        Action<ModelConfigurationBuilder>? ConventionsConfiguration { get; }
        Action<ModelBuilder>? ModelConfiguration { get; }
    }
}
