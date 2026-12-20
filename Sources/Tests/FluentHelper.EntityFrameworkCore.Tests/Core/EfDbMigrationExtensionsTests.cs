using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbMigrationExtensionsTests
    {
        private const string InitialMigrationSuffix = "_InitialCreate";

        private string _dbFile = string.Empty;
        private ServiceProvider _serviceProvider = null!;
        private IDbContext _dbContext = null!;

        [SetUp]
        public void SetUp()
        {
            _dbFile = Path.Combine(Path.GetTempPath(), $"fluenthelper-migrations-{Guid.NewGuid():N}.db");

            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddFluentDbContext(dbConfigBuilder => dbConfigBuilder
                .WithDbProvider(o => o.UseSqlite($"Data Source={_dbFile}"))
                .WithMappingFromAssemblyOf<TestEntityMap>()
                .WithMigrationsAssemblyOf<TestEntityMap>());

            _serviceProvider = serviceCollection.BuildServiceProvider();
            _dbContext = _serviceProvider.GetRequiredService<IDbContext>();
        }

        [TearDown]
        public void TearDown()
        {
            _dbContext.Dispose();
            _serviceProvider.Dispose();

            SqliteConnection.ClearAllPools();
            if (File.Exists(_dbFile))
                File.Delete(_dbFile);
        }

        [Test]
        public void Verify_Migration_IsPending_BeforeMigrate()
        {
            var pending = _dbContext.GetPendingMigrations();

            Assert.That(pending, Has.Count.EqualTo(1));
            Assert.That(pending[0], Does.EndWith(InitialMigrationSuffix));
            Assert.That(_dbContext.GetAppliedMigrations(), Is.Empty);
        }

        [Test]
        public void Verify_Migrate_AppliesMigrations_And_CreatesSchema()
        {
            _dbContext.Migrate();

            Assert.That(_dbContext.GetPendingMigrations(), Is.Empty);
            Assert.That(_dbContext.GetAppliedMigrations().Single(), Does.EndWith(InitialMigrationSuffix));

            _dbContext.Add(new TestEntity { Id = Guid.NewGuid(), Name = "name", Description = "description" });
            _dbContext.SaveChanges();

            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Verify_Migrate_IsIdempotent()
        {
            _dbContext.Migrate();

            Assert.DoesNotThrow(() => _dbContext.Migrate());
            Assert.That(_dbContext.GetAppliedMigrations(), Has.Count.EqualTo(1));
        }

        [Test]
        public void Verify_Migrate_Works_AfterCreatingNewContext()
        {
            _dbContext.CreateNewContext();
            _dbContext.Migrate();

            _dbContext.CreateNewContext();

            Assert.That(_dbContext.GetPendingMigrations(), Is.Empty);
        }

        [Test]
        public async Task Verify_MigrateAsync_AppliesMigrations()
        {
            Assert.That(await _dbContext.GetPendingMigrationsAsync(), Has.Count.EqualTo(1));

            await _dbContext.MigrateAsync();

            Assert.That(await _dbContext.GetPendingMigrationsAsync(), Is.Empty);
            Assert.That((await _dbContext.GetAppliedMigrationsAsync()).Single(), Does.EndWith(InitialMigrationSuffix));
        }
    }
}
