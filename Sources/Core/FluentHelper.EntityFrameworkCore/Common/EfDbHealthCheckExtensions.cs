using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Common
{
    public static class EfDbHealthCheckExtensions
    {
        public const string DefaultName = "FluentDbContext";

        /// <summary>
        /// Add a health check verifying that the database of the registered IDbContext can be reached:
        /// services.AddHealthChecks().AddFluentDbContextCheck().
        /// By default it uses CanConnectAsync; a custom test query can check something more specific, returning false when the database is not healthy.
        /// The IDbContext is resolved from the services every time the check runs
        /// </summary>
        /// <param name="builder"></param>
        /// <param name="name">the name of the health check</param>
        /// <param name="failureStatus">the status reported when the check fails; Unhealthy if not specified</param>
        /// <param name="tags">tags to filter the health checks</param>
        /// <param name="customTestQuery">a custom query executed instead of CanConnectAsync</param>
        /// <returns></returns>
        /// <exception cref="ArgumentNullException"></exception>
        public static IHealthChecksBuilder AddFluentDbContextCheck(this IHealthChecksBuilder builder,
            string name = DefaultName,
            HealthStatus? failureStatus = null,
            IEnumerable<string>? tags = null,
            Func<IDbContext, CancellationToken, Task<bool>>? customTestQuery = null)
        {
            ArgumentNullException.ThrowIfNull(builder);
            ArgumentException.ThrowIfNullOrWhiteSpace(name);

            return builder.Add(new HealthCheckRegistration(
                name,
                serviceProvider => new EfDbHealthCheck(serviceProvider.GetRequiredService<IDbContext>(), customTestQuery),
                failureStatus,
                tags));
        }
    }
}
