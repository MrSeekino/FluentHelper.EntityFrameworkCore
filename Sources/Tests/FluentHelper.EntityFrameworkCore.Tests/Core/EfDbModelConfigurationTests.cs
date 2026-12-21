using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbModelConfigurationTests
    {
        private sealed class ConventionsDesignTimeContextFactory : EfDbDesignTimeContextFactory
        {
            protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
            {
                dbConfigBuilder
                    .WithDbProvider(o => o.UseSqlite("Data Source=:memory:"))
                    .WithMappingFromAssemblyOf<TestEntityMap>()
                    .WithConventions(c => c.Properties<string>().HaveMaxLength(30));
            }
        }

        private readonly List<ServiceProvider> _serviceProviders = [];

        [TearDown]
        public void TearDown()
        {
            foreach (ServiceProvider serviceProvider in _serviceProviders)
                serviceProvider.Dispose();

            _serviceProviders.Clear();
        }

        private IDbContext CreateDbContext(Action<EfDbConfigBuilder> configure)
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddFluentDbContext(dbConfigBuilder =>
            {
                dbConfigBuilder
                    .WithDbProvider(o => o.UseSqlite("Data Source=:memory:"))
                    .WithMappingFromAssemblyOf<TestEntityMap>();

                configure(dbConfigBuilder);
            });

            ServiceProvider serviceProvider = serviceCollection.BuildServiceProvider();
            _serviceProviders.Add(serviceProvider);

            return serviceProvider.GetRequiredService<IDbContext>();
        }

        private static IEntityType GetTestEntityType(IDbContext dbContext) => dbContext.GetContext().Model.FindEntityType(typeof(TestEntity))!;

        [Test]
        public void Verify_Conventions_AreApplied_ToTheWholeModel()
        {
            IDbContext dbContext = CreateDbContext(b => b.WithConventions(c => c.Properties<string>().HaveMaxLength(50)));

            IEntityType entityType = GetTestEntityType(dbContext);
            Assert.That(entityType.FindProperty(nameof(TestEntity.Name))!.GetMaxLength(), Is.EqualTo(50));
            Assert.That(entityType.FindProperty(nameof(TestEntity.Description))!.GetMaxLength(), Is.EqualTo(50));
        }

        [Test]
        public void Verify_ModelConfiguration_IsApplied_After_Mappings()
        {
            IDbContext dbContext = CreateDbContext(b => b.WithModelConfiguration(m => m.Entity<TestEntity>().ToTable("Renamed")));

            Assert.That(GetTestEntityType(dbContext).GetTableName(), Is.EqualTo("Renamed"));
        }

        [Test]
        public void Verify_MultipleConfigurations_AreApplied_InOrder()
        {
            IDbContext dbContext = CreateDbContext(b => b
                .WithConventions(c => c.Properties<string>().HaveMaxLength(50))
                .WithConventions(c => c.Properties<string>().AreUnicode(false))
                .WithModelConfiguration(m => m.Entity<TestEntity>().ToTable("First"))
                .WithModelConfiguration(m => m.Entity<TestEntity>().ToTable("Second")));

            IEntityType entityType = GetTestEntityType(dbContext);
            Assert.That(entityType.FindProperty(nameof(TestEntity.Name))!.GetMaxLength(), Is.EqualTo(50));
            Assert.That(entityType.FindProperty(nameof(TestEntity.Name))!.IsUnicode(), Is.False);
            Assert.That(entityType.GetTableName(), Is.EqualTo("Second"));
        }

        [Test]
        public void Verify_EachConfiguration_Has_ItsOwnModel()
        {
            IDbContext withConventions = CreateDbContext(b => b.WithConventions(c => c.Properties<string>().HaveMaxLength(50)));
            IDbContext withoutConventions = CreateDbContext(b => { });

            Assert.That(GetTestEntityType(withConventions).FindProperty(nameof(TestEntity.Name))!.GetMaxLength(), Is.EqualTo(50));
            Assert.That(GetTestEntityType(withoutConventions).FindProperty(nameof(TestEntity.Name))!.GetMaxLength(), Is.Null);
        }

        [Test]
        public void Verify_ModelCacheKey_Depends_On_TheConfiguration()
        {
            IDbContext dbContext = CreateDbContext(b => b.WithConventions(c => c.Properties<string>().HaveMaxLength(50)));
            IDbContext otherDbContext = CreateDbContext(b => b.WithConventions(c => c.Properties<string>().HaveMaxLength(50)));

            var modelCacheKeyFactory = new EfDbModelCacheKeyFactory();
            object key = modelCacheKeyFactory.Create(dbContext.GetContext(), false);

            Assert.That(modelCacheKeyFactory.Create(dbContext.CreateNewContext(), false), Is.EqualTo(key));
            Assert.That(modelCacheKeyFactory.Create(otherDbContext.GetContext(), false), Is.Not.EqualTo(key));
            Assert.That(modelCacheKeyFactory.Create(dbContext.GetContext(), true), Is.Not.EqualTo(key));
        }

        [Test]
        public void Verify_Model_Can_Be_Built_Again_With_TheSame_Maps()
        {
            // with many configurations EntityFramework does not keep every model in its cache and builds them again,
            // applying the same map instances to a new ModelBuilder
            for (int i = 0; i < 150; i++)
            {
                IDbContext dbContext = CreateDbContext(b => { });

                Assert.That(dbContext.GetContext().Model.FindEntityType(typeof(TestEntity)), Is.Not.Null);
                Assert.That(dbContext.CreateNewContext().Model.FindEntityType(typeof(TestEntity)), Is.Not.Null);
            }
        }

        [Test]
        public void Verify_DesignTimeFactory_Applies_Conventions()
        {
            using (EfDbModel dbModel = new ConventionsDesignTimeContextFactory().CreateDbContext([]))
            {
                IEntityType entityType = dbModel.Model.FindEntityType(typeof(TestEntity))!;
                Assert.That(entityType.FindProperty(nameof(TestEntity.Name))!.GetMaxLength(), Is.EqualTo(30));
            }
        }
    }
}
