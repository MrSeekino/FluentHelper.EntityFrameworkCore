using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Common
{
    /// <summary>
    /// Health check verifying that the database of an IDbContext can be reached
    /// </summary>
    internal sealed class EfDbHealthCheck : IHealthCheck
    {
        private readonly IDbContext _dbContext;
        private readonly Func<IDbContext, CancellationToken, Task<bool>>? _customTestQuery;

        public EfDbHealthCheck(IDbContext dbContext, Func<IDbContext, CancellationToken, Task<bool>>? customTestQuery)
        {
            _dbContext = dbContext;
            _customTestQuery = customTestQuery;
        }

        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                bool isHealthy = _customTestQuery == null
                    ? await _dbContext.CanConnectAsync(cancellationToken).ConfigureAwait(false)
                    : await _customTestQuery(_dbContext, cancellationToken).ConfigureAwait(false);

                if (!isHealthy)
                {
                    string failureMessage = _customTestQuery == null
                        ? "Cannot connect to the database"
                        : "The test query failed";
                    return new HealthCheckResult(context.Registration.FailureStatus, failureMessage);
                }

                return HealthCheckResult.Healthy();
            }
            catch (Exception exception) when (exception is not OperationCanceledException)
            {
                return new HealthCheckResult(context.Registration.FailureStatus, "An exception occurred while checking the database", exception);
            }
        }
    }
}
