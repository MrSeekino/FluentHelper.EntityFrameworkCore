using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using NUnit.Framework;
using System.Reflection;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbDesignTimeContextFactoryTests
    {
        private sealed class CustomMigrationsAssemblyFactory : EfDbDesignTimeContextFactory
        {
            public string[]? ReceivedArgs { get; private set; }

            protected override void Configure(EfDbConfigBuilder dbConfigBuilder, string[] args)
            {
                ReceivedArgs = args;
                dbConfigBuilder
                    .WithDbProvider(o => o.UseSqlite("Data Source=:memory:"))
                    .WithMappingFromAssemblyOf<TestEntityMap>()
                    .WithMigrationsAssembly(typeof(DbContext).Assembly);
            }
        }

        [Test]
        public void Verify_CreateDbContext_Creates_ConfiguredContext()
        {
            using (EfDbModel dbModel = new TestDesignTimeContextFactory().CreateDbContext([]))
            {
                Assert.That(dbModel.Database.ProviderName, Is.EqualTo("Microsoft.EntityFrameworkCore.Sqlite"));
                Assert.That(dbModel.Model.FindEntityType(typeof(TestEntity)), Is.Not.Null);
            }
        }

        [Test]
        public void Verify_CreateDbContext_Uses_FactoryAssembly_AsDefaultMigrationsAssembly()
        {
            using (EfDbModel dbModel = new TestDesignTimeContextFactory().CreateDbContext([]))
            {
                Assembly migrationsAssembly = dbModel.GetService<IMigrationsAssembly>().Assembly;
                Assert.That(migrationsAssembly, Is.EqualTo(typeof(TestDesignTimeContextFactory).Assembly));
            }
        }

        [Test]
        public void Verify_CreateDbContext_Allows_Overriding_MigrationsAssembly_And_Receives_Args()
        {
            CustomMigrationsAssemblyFactory factory = new();
            using (EfDbModel dbModel = factory.CreateDbContext(["a", "b"]))
            {
                Assembly migrationsAssembly = dbModel.GetService<IMigrationsAssembly>().Assembly;
                Assert.That(migrationsAssembly, Is.EqualTo(typeof(DbContext).Assembly));
                Assert.That(factory.ReceivedArgs, Is.EqualTo(["a", "b"]));
            }
        }

        [Test]
        public void Verify_CreateDbContext_CreatesNewMaps_AtEveryCall()
        {
            TestDesignTimeContextFactory factory = new();

            using (EfDbModel first = factory.CreateDbContext([]))
            {
                using (EfDbModel second = factory.CreateDbContext([]))
                {
                    Assert.That(first.Model, Is.Not.Null);
                    Assert.That(second.Model, Is.Not.Null);
                    Assert.That(first.MappingsLength, Is.EqualTo(1));
                    Assert.That(second.MappingsLength, Is.EqualTo(1));
                }
            }
        }
    }
}
