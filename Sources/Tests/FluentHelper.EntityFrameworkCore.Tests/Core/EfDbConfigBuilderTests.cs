using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using NUnit.Framework;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbConfigBuilderTests
    {
        [Test]
        public void Verify_EfDbConfigBuilder_WithDbConfiguration_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithDbConfiguration(x => { })
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.DbConfiguration, Is.Not.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithDbProvider_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithDbProvider(x => { })
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.DbProvider, Is.Not.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithLazyLoadingProxies_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithLazyLoadingProxies()
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.LazyLoadingProxiesBehaviour, Is.Not.Null);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Verify_EfDbConfigBuilder_WithSensitiveDataLogging_Works(bool enableSensitiveDataLogging)
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithSensitiveDataLogging(enableSensitiveDataLogging)
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.EnableSensitiveDataLogging, Is.EqualTo(enableSensitiveDataLogging));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Verify_EfDbConfigBuilder_WithDetailedErrors_Works(bool detailedErrors)
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithDetailedErrors(detailedErrors)
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.EnableDetailedErrors, Is.EqualTo(detailedErrors));
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithLogAction_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithLogAction((l, e, m) => { })
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.LogAction, Is.Not.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithWarningsConfiguration_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithWarningsConfiguration(x => x.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.CoreEventId.SensitiveDataLoggingEnabledWarning))
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.WarningsConfigurationBuilderAction, Is.Not.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithMappingFromAssemblyOf_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithMappingFromAssemblyOf<TestEntityMap>()
                                .Build();

            Assert.That(efDbConfig, Is.Not.Null);
            Assert.That(efDbConfig.MappingAssemblies.Count, Is.EqualTo(1));
        }

        [Test]
        public void Verify_EfDbConfigBuilder_MigrationsAssembly_IsNull_ByDefault()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder().Build();

            Assert.That(efDbConfig.MigrationsAssembly, Is.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithMigrationsAssemblyOf_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithMigrationsAssemblyOf<TestEntityMap>()
                                .Build();

            Assert.That(efDbConfig.MigrationsAssembly, Is.EqualTo(typeof(TestEntityMap).Assembly));
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithMigrationsAssembly_Works()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithMigrationsAssembly(typeof(EfDbConfigBuilder).Assembly)
                                .Build();

            Assert.That(efDbConfig.MigrationsAssembly, Is.EqualTo(typeof(EfDbConfigBuilder).Assembly));
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithMigrationsAssembly_Throws_When_Null()
        {
            Assert.Throws<System.ArgumentNullException>(() => new EfDbConfigBuilder().WithMigrationsAssembly(null!));
        }

        [Test]
        public void Verify_EfDbConfigBuilder_Conventions_And_ModelConfiguration_AreNull_ByDefault()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder().Build();

            Assert.That(efDbConfig.ConventionsConfiguration, Is.Null);
            Assert.That(efDbConfig.ModelConfiguration, Is.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithConventions_And_WithModelConfiguration_Work()
        {
            IDbConfig efDbConfig = new EfDbConfigBuilder()
                                .WithConventions(c => { })
                                .WithModelConfiguration(m => { })
                                .Build();

            Assert.That(efDbConfig.ConventionsConfiguration, Is.Not.Null);
            Assert.That(efDbConfig.ModelConfiguration, Is.Not.Null);
        }

        [Test]
        public void Verify_EfDbConfigBuilder_WithConventions_And_WithModelConfiguration_Throw_When_Null()
        {
            Assert.Throws<System.ArgumentNullException>(() => new EfDbConfigBuilder().WithConventions(null!));
            Assert.Throws<System.ArgumentNullException>(() => new EfDbConfigBuilder().WithModelConfiguration(null!));
        }
    }
}
