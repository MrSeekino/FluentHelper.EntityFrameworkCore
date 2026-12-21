using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbContextDetachedTests
    {
        private static readonly string[] _checkArray = ["Mario"];

        private string _dbFile = string.Empty;
        private ServiceProvider _serviceProvider = null!;
        private IDbContext _dbContext = null!;

        private readonly Guid _marioId = Guid.NewGuid();
        private readonly Guid _luigiId = Guid.NewGuid();

        [SetUp]
        public void SetUp()
        {
            _dbFile = Path.Combine(Path.GetTempPath(), $"fluenthelper-detached-{Guid.NewGuid():N}.db");

            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddFluentDbContext(dbConfigBuilder => dbConfigBuilder
                .WithDbProvider(o => o.UseSqlite($"Data Source={_dbFile}"))
                .WithMappingFromAssemblyOf<TestEntityMap>());

            _serviceProvider = serviceCollection.BuildServiceProvider();
            _dbContext = _serviceProvider.GetRequiredService<IDbContext>();

            _dbContext.ExecuteOnDatabase(db => db.EnsureCreated());
            _dbContext.AddRange(
            [
                new TestEntity { Id = _marioId, Name = "Mario", Description = "red" },
                new TestEntity { Id = _luigiId, Name = "Luigi", Description = "green" },
            ]);
            _dbContext.SaveChanges();

            // the tests work with entities not tracked by the context, like the ones received by an api
            _dbContext.ClearTracker();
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

        private TestEntity Read(Guid id) => _dbContext.QueryNoTracking<TestEntity>().Single(e => e.Id == id);

        [Test]
        public void Verify_Update_Saves_All_Properties_Of_DetachedEntity()
        {
            _dbContext.Update(new TestEntity { Id = _marioId, Name = "Super Mario", Description = "blue" });
            int affected = _dbContext.SaveChanges();

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(Read(_marioId).Name, Is.EqualTo("Super Mario"));
            Assert.That(Read(_marioId).Description, Is.EqualTo("blue"));
        }

        [Test]
        public void Verify_UpdateRange_Saves_DetachedEntities()
        {
            _dbContext.UpdateRange(
            [
                new TestEntity { Id = _marioId, Name = "Mario", Description = "1" },
                new TestEntity { Id = _luigiId, Name = "Luigi", Description = "2" },
            ]);

            Assert.That(_dbContext.SaveChanges(), Is.EqualTo(2));
            Assert.That(Read(_marioId).Description, Is.EqualTo("1"));
            Assert.That(Read(_luigiId).Description, Is.EqualTo("2"));
        }

        [Test]
        public void Verify_Attach_Saves_Only_ModifiedProperties()
        {
            // the detached copy has an outdated description: with Attach only the properties modified afterwards are saved
            TestEntity detached = new() { Id = _marioId, Name = "Mario", Description = "outdated" };

            _dbContext.Attach(detached);
            detached.Name = "Super Mario";
            _dbContext.SaveChanges();

            Assert.That(Read(_marioId).Name, Is.EqualTo("Super Mario"));
            Assert.That(Read(_marioId).Description, Is.EqualTo("red"));
        }

        [Test]
        public void Verify_AttachRange_Tracks_Entities_As_Unchanged()
        {
            TestEntity mario = new() { Id = _marioId, Name = "Mario", Description = "red" };
            TestEntity luigi = new() { Id = _luigiId, Name = "Luigi", Description = "green" };

            _dbContext.AttachRange([mario, luigi]);

            Assert.That(_dbContext.Entry(mario).State, Is.EqualTo(EntityState.Unchanged));
            Assert.That(_dbContext.Entry(luigi).State, Is.EqualTo(EntityState.Unchanged));
            Assert.That(_dbContext.SaveChanges(), Is.Zero);
        }

        [Test]
        public void Verify_Entry_Exposes_State_And_OriginalValues()
        {
            TestEntity detached = new() { Id = _marioId, Name = "Mario", Description = "red" };
            _dbContext.Attach(detached);

            detached.Name = "Super Mario";
            EntityEntry<TestEntity> entry = _dbContext.Entry(detached);
            entry.DetectChanges();

            Assert.That(entry.State, Is.EqualTo(EntityState.Modified));
            Assert.That(entry.Property(e => e.Name).IsModified, Is.True);
            Assert.That(entry.Property(e => e.Name).OriginalValue, Is.EqualTo("Mario"));
            Assert.That(entry.Property(e => e.Description).IsModified, Is.False);
        }

        [Test]
        public void Verify_Find_Returns_Entity_Or_Null()
        {
            Assert.That(_dbContext.Find<TestEntity>(_marioId)!.Name, Is.EqualTo("Mario"));
            Assert.That(_dbContext.Find<TestEntity>(Guid.NewGuid()), Is.Null);
        }

        [Test]
        public void Verify_Find_Returns_TrackedEntity_NotYetSaved()
        {
            TestEntity added = new() { Id = Guid.NewGuid(), Name = "Peach" };
            _dbContext.Add(added);

            Assert.That(_dbContext.Find<TestEntity>(added.Id), Is.SameAs(added));
        }

        [Test]
        public async Task Verify_FindAsync_Works_With_Key_And_CancellationToken()
        {
            using (CancellationTokenSource cancellationTokenSource = new())
            {
                TestEntity? byKey = await _dbContext.FindAsync<TestEntity>(_luigiId, cancellationTokenSource.Token);
                TestEntity? byKeyValues = await _dbContext.FindAsync<TestEntity>([_marioId], cancellationTokenSource.Token);
                TestEntity? missing = await _dbContext.FindAsync<TestEntity>(Guid.NewGuid());

                Assert.That(byKey!.Name, Is.EqualTo("Luigi"));
                Assert.That(byKeyValues!.Name, Is.EqualTo("Mario"));
                Assert.That(missing, Is.Null);
            }
        }

        [Test]
        public void Verify_Remove_Deletes_DetachedEntity()
        {
            _dbContext.Remove(new TestEntity { Id = _luigiId });

            Assert.That(_dbContext.SaveChanges(), Is.EqualTo(1));
            Assert.That(_dbContext.QueryNoTracking<TestEntity>().Select(e => e.Name), Is.EqualTo(_checkArray));
        }
    }
}
