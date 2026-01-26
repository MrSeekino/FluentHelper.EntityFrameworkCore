using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System.Collections.Generic;
using System.Linq;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class DependencyInjectionExtensionsTests
    {
        [Test]
        public void Verify_AddFluentDbContext_WorksCorrectly_WithContextBuilder()
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();

            serviceCollection.AddFluentDbContext(dbConfigBuilder =>
            {
                dbConfigBuilder
                    .WithDbConfiguration(x => { })
                    .WithDbProvider(x => { })
                    .WithLazyLoadingProxies()
                    .WithDetailedErrors(true)
                    .WithWarningsConfiguration(w => w.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.SensitiveDataLoggingEnabledWarning))
                    .WithLogAction((x, y, z) => { })
                    .WithMappingFromAssemblyOf<TestEntityMap>();
            });

            ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();

            IDbConfig dbConfig = serviceProvider.GetRequiredService<IDbConfig>();
            Assert.That(dbConfig, Is.Not.Null);
            Assert.That(dbConfig.DbConfiguration, Is.Not.Null);
            Assert.That(dbConfig.DbProvider, Is.Not.Null);
            Assert.That(dbConfig.LogAction, Is.Not.Null);
            Assert.That(dbConfig.EnableDetailedErrors, Is.True);
            Assert.That(dbConfig.EnableSensitiveDataLogging, Is.False);
            Assert.That(dbConfig.LazyLoadingProxiesBehaviour, Is.Not.Null);
            Assert.That(dbConfig.WarningsConfigurationBuilderAction, Is.Not.Null);
            Assert.That(dbConfig.MappingAssemblies.Count, Is.EqualTo(1));

            IEnumerable<IDbMap> dbMaps = serviceProvider.GetServices<IDbMap>();
            Assert.That(dbMaps, Is.Not.Null);
            Assert.That(dbMaps.Count(), Is.EqualTo(1));
            Assert.That(dbMaps.First().GetType(), Is.EqualTo(typeof(TestEntityMap)));

            IDbContext dbContext = serviceProvider.GetRequiredService<IDbContext>();
            Assert.That(dbContext, Is.Not.Null);
        }

        [Test]
        public void Verify_AddFluentDbContext_WorksCorrectly_WithDirectContext()
        {
            IDbContext dbContext = Substitute.For<IDbContext>();

            ServiceCollection serviceCollection = new();
            serviceCollection.AddFluentDbContext(dbContext);

            ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();

            IDbContext dbContextRetrieved = serviceProvider.GetRequiredService<IDbContext>();
            Assert.That(dbContextRetrieved, Is.Not.Null);
            ClassicAssert.AreEqual(dbContextRetrieved, dbContext);
        }
    }
}
