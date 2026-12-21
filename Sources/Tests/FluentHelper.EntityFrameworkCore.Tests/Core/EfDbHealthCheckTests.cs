using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.InMemory;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using NSubstitute;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbHealthCheckTests
    {
        private string _dbFile = string.Empty;

        [SetUp]
        public void SetUp()
        {
            _dbFile = Path.Combine(Path.GetTempPath(), $"fluenthelper-health-{Guid.NewGuid():N}.db");
        }

        [TearDown]
        public void TearDown()
        {
            SqliteConnection.ClearAllPools();
            if (File.Exists(_dbFile))
                File.Delete(_dbFile);

            InMemoryProviderExtensions.ClearMemoryContext();
        }

        private static ServiceProvider CreateServices(string connectionString, Action<IHealthChecksBuilder> addHealthChecks)
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddFluentDbContext(dbConfigBuilder => dbConfigBuilder
                .WithDbProvider(o => o.UseSqlite(connectionString))
                .WithMappingFromAssemblyOf<TestEntityMap>());

            addHealthChecks(serviceCollection.AddHealthChecks());

            return serviceCollection.BuildServiceProvider();
        }

        private ServiceProvider CreateServicesWithDatabase(Action<IHealthChecksBuilder> addHealthChecks)
        {
            ServiceProvider serviceProvider = CreateServices($"Data Source={_dbFile}", addHealthChecks);

            using (IServiceScope scope = serviceProvider.CreateScope())
            {
                scope.ServiceProvider.GetRequiredService<IDbContext>().ExecuteOnDatabase(db => db.EnsureCreated());
            }

            return serviceProvider;
        }

        private static string MissingDatabaseConnectionString => $"Data Source={Path.Combine(Path.GetTempPath(), $"missing-{Guid.NewGuid():N}", "missing.db")}";

        [Test]
        public async Task Verify_Check_IsHealthy_When_Database_IsReachable()
        {
            using (ServiceProvider serviceProvider = CreateServicesWithDatabase(b => b.AddFluentDbContextCheck()))
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                Assert.That(report.Status, Is.EqualTo(HealthStatus.Healthy));
                Assert.That(report.Entries.Keys, Is.EqualTo(new[] { EfDbHealthCheckExtensions.DefaultName }));
            }
        }

        [Test]
        public async Task Verify_Check_IsUnhealthy_When_Database_IsNotReachable()
        {
            using (ServiceProvider serviceProvider = CreateServices(MissingDatabaseConnectionString, b => b.AddFluentDbContextCheck()))
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                HealthReportEntry entry = report.Entries[EfDbHealthCheckExtensions.DefaultName];
                Assert.That(entry.Status, Is.EqualTo(HealthStatus.Unhealthy));
                Assert.That(entry.Description, Is.EqualTo("Cannot connect to the database"));
            }
        }

        [Test]
        public async Task Verify_Check_Uses_FailureStatus()
        {
            using (ServiceProvider serviceProvider = CreateServices(MissingDatabaseConnectionString, b => b.AddFluentDbContextCheck(failureStatus: HealthStatus.Degraded)))
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                Assert.That(report.Status, Is.EqualTo(HealthStatus.Degraded));
            }
        }

        [Test]
        public async Task Verify_Check_Uses_CustomTestQuery()
        {
            using (ServiceProvider serviceProvider = CreateServicesWithDatabase(b => b
                .AddFluentDbContextCheck("tables", customTestQuery: async (dbContext, cancellationToken) =>
                    await dbContext.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM Test").SingleAsync(cancellationToken) >= 0)
                .AddFluentDbContextCheck("failing", customTestQuery: (dbContext, cancellationToken) => Task.FromResult(false))))
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                Assert.That(report.Entries["tables"].Status, Is.EqualTo(HealthStatus.Healthy));
                Assert.That(report.Entries["failing"].Status, Is.EqualTo(HealthStatus.Unhealthy));
                Assert.That(report.Entries["failing"].Description, Is.EqualTo("The test query failed"));
            }
        }

        [Test]
        public async Task Verify_Check_IsUnhealthy_With_Exception_When_CustomTestQuery_Throws()
        {
            using (ServiceProvider serviceProvider = CreateServicesWithDatabase(b => b
                .AddFluentDbContextCheck(customTestQuery: async (dbContext, cancellationToken) =>
                    await dbContext.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM MissingTable").SingleAsync(cancellationToken) >= 0)))
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                HealthReportEntry entry = report.Entries[EfDbHealthCheckExtensions.DefaultName];
                Assert.That(entry.Status, Is.EqualTo(HealthStatus.Unhealthy));
                Assert.That(entry.Exception, Is.Not.Null);
                Assert.That(entry.Exception!.Message, Does.Contain("MissingTable"));
            }
        }

        [Test]
        public async Task Verify_Check_Uses_Name_And_Tags()
        {
            using (ServiceProvider serviceProvider = CreateServicesWithDatabase(b => b.AddFluentDbContextCheck("database", tags: ["ready"])))
            {
                HealthCheckService healthCheckService = serviceProvider.GetRequiredService<HealthCheckService>();

                HealthReport readyReport = await healthCheckService.CheckHealthAsync(registration => registration.Tags.Contains("ready"));
                HealthReport liveReport = await healthCheckService.CheckHealthAsync(registration => registration.Tags.Contains("live"));

                Assert.That(readyReport.Entries.Keys, Is.EqualTo(new[] { "database" }));
                Assert.That(readyReport.Entries["database"].Tags, Is.EqualTo(new[] { "ready" }));
                Assert.That(liveReport.Entries, Is.Empty);
            }
        }

        [Test]
        public async Task Verify_Check_IsHealthy_With_InMemoryProvider()
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddInMemoryContext();
            serviceCollection.AddHealthChecks().AddFluentDbContextCheck();

            using (ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider())
            {
                HealthReport report = await serviceProvider.GetRequiredService<HealthCheckService>().CheckHealthAsync();

                Assert.That(report.Status, Is.EqualTo(HealthStatus.Healthy));
            }
        }

        [Test]
        public void Verify_Check_Propagates_Cancellation()
        {
            var healthCheck = new EfDbHealthCheck(Substitute.For<IDbContext>(), (dbContext, cancellationToken) => throw new OperationCanceledException());
            var context = new HealthCheckContext { Registration = new HealthCheckRegistration("test", healthCheck, HealthStatus.Unhealthy, null) };

            Assert.ThrowsAsync<OperationCanceledException>(() => healthCheck.CheckHealthAsync(context, CancellationToken.None));
        }

        [Test]
        public void Verify_AddFluentDbContextCheck_Validates_Arguments()
        {
            IHealthChecksBuilder builder = new ServiceCollection().AddHealthChecks();

            Assert.Throws<ArgumentNullException>(() => EfDbHealthCheckExtensions.AddFluentDbContextCheck(null!));
            Assert.Throws<ArgumentException>(() => builder.AddFluentDbContextCheck(" "));
        }
    }
}
