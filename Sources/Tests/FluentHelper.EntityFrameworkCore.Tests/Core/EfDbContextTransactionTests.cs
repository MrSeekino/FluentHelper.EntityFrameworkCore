using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbContextTransactionTests
    {
        private sealed class TransientTestException : Exception
        {
            public TransientTestException() : base("transient failure") { }
        }

        private sealed class TestRetryingExecutionStrategy : ExecutionStrategy
        {
            public TestRetryingExecutionStrategy(ExecutionStrategyDependencies dependencies)
                : base(dependencies, maxRetryCount: 3, maxRetryDelay: TimeSpan.Zero)
            { }

            protected override bool ShouldRetryOn(Exception exception) => exception is TransientTestException;

            protected override TimeSpan? GetNextDelay(Exception lastException) => base.GetNextDelay(lastException) == null ? null : TimeSpan.Zero;
        }

        private string _dbFile = string.Empty;
        private ServiceProvider? _serviceProvider;

        [SetUp]
        public void SetUp()
        {
            _dbFile = Path.Combine(Path.GetTempPath(), $"fluenthelper-tx-{Guid.NewGuid():N}.db");
        }

        [TearDown]
        public void TearDown()
        {
            _serviceProvider?.Dispose();

            SqliteConnection.ClearAllPools();
            if (File.Exists(_dbFile))
                File.Delete(_dbFile);
        }

        private IDbContext CreateDbContext(bool retryOnFailure = false)
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddLogging();
            serviceCollection.AddFluentDbContext(dbConfigBuilder => dbConfigBuilder
                .WithDbProvider(o => o.UseSqlite($"Data Source={_dbFile}", sqlite =>
                {
                    if (retryOnFailure)
                        sqlite.ExecutionStrategy(dependencies => new TestRetryingExecutionStrategy(dependencies));
                }))
                .WithMappingFromAssemblyOf<TestEntityMap>());

            _serviceProvider = serviceCollection.BuildServiceProvider();

            IDbContext dbContext = _serviceProvider.GetRequiredService<IDbContext>();
            dbContext.ExecuteOnDatabase(db => db.EnsureCreated());
            return dbContext;
        }

        private static TestEntity NewEntity(string name) => new() { Id = Guid.NewGuid(), Name = name, Description = name };

        [Test]
        public void Verify_ExecuteInTransaction_Saves_And_Commits()
        {
            IDbContext dbContext = CreateDbContext();

            dbContext.ExecuteInTransaction(ctx => ctx.Add(NewEntity("Mario")));

            Assert.That(dbContext.IsTransactionOpen(), Is.False);
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Select(e => e.Name), Is.EqualTo(["Mario"]));
        }

        [Test]
        public void Verify_ExecuteInTransaction_RollsBack_When_OperationThrows()
        {
            IDbContext dbContext = CreateDbContext();

            InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() => dbContext.ExecuteInTransaction(ctx =>
            {
                ctx.Add(NewEntity("Mario"));
                ctx.SaveChanges();
                throw new InvalidOperationException("business error");
            }));

            Assert.That(exception!.Message, Is.EqualTo("business error"));
            Assert.That(dbContext.IsTransactionOpen(), Is.False);
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Count(), Is.Zero);
        }

        [Test]
        public void Verify_ExecuteInTransaction_Returns_Result()
        {
            IDbContext dbContext = CreateDbContext();

            int count = dbContext.ExecuteInTransaction(ctx =>
            {
                ctx.AddRange([NewEntity("Mario"), NewEntity("Luigi")]);
                ctx.SaveChanges();
                return ctx.Query<TestEntity>().Count();
            });

            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public void Verify_ManualTransaction_IsNotAllowed_WithRetryingStrategy()
        {
            IDbContext dbContext = CreateDbContext(retryOnFailure: true);

            Assert.Throws<InvalidOperationException>(() =>
            {
                using IDbContextTransaction transaction = dbContext.BeginTransaction();
                dbContext.Add(NewEntity("Mario"));
                dbContext.SaveChanges();
            });
        }

        [Test]
        public void Verify_ExecuteInTransaction_Retries_WithoutDuplicates()
        {
            IDbContext dbContext = CreateDbContext(retryOnFailure: true);
            int attempts = 0;

            dbContext.ExecuteInTransaction(ctx =>
            {
                attempts++;
                ctx.Add(NewEntity("Mario"));

                if (attempts == 1)
                    throw new TransientTestException();
            });

            Assert.That(attempts, Is.EqualTo(2));
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Verify_ExecuteInTransaction_Retries_After_Saved_Changes_Are_RolledBack()
        {
            IDbContext dbContext = CreateDbContext(retryOnFailure: true);
            int attempts = 0;

            dbContext.ExecuteInTransaction(ctx =>
            {
                attempts++;
                ctx.Add(NewEntity($"attempt {attempts}"));
                ctx.SaveChanges();

                if (attempts < 3)
                    throw new TransientTestException();
            });

            Assert.That(attempts, Is.EqualTo(3));
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Select(e => e.Name), Is.EqualTo(["attempt 3"]));
        }

        [Test]
        public async Task Verify_ExecuteInTransactionAsync_Retries_And_Returns_Result()
        {
            IDbContext dbContext = CreateDbContext(retryOnFailure: true);
            int attempts = 0;

            int count = await dbContext.ExecuteInTransactionAsync(async (ctx, cancellationToken) =>
            {
                attempts++;
                await ctx.AddAsync(NewEntity("Luigi"), cancellationToken);
                await ctx.SaveChangesAsync(cancellationToken);

                if (attempts == 1)
                    throw new TransientTestException();

                return await ctx.Query<TestEntity>().CountAsync(cancellationToken);
            });

            Assert.That(attempts, Is.EqualTo(2));
            Assert.That(count, Is.EqualTo(1));
            Assert.That(dbContext.IsTransactionOpen(), Is.False);
        }

        [Test]
        public void Verify_ExecuteInTransactionAsync_RollsBack_When_OperationThrows()
        {
            IDbContext dbContext = CreateDbContext();

            Assert.ThrowsAsync<InvalidOperationException>(() => dbContext.ExecuteInTransactionAsync(async (ctx, cancellationToken) =>
            {
                await ctx.AddAsync(NewEntity("Mario"), cancellationToken);
                await ctx.SaveChangesAsync(cancellationToken);
                throw new InvalidOperationException("business error");
            }));

            Assert.That(dbContext.IsTransactionOpen(), Is.False);
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Count(), Is.Zero);
        }

        [Test]
        public void Verify_ExecuteInTransaction_Throws_When_A_Transaction_IsOpen()
        {
            IDbContext dbContext = CreateDbContext();
            dbContext.BeginTransaction();

            Assert.Throws<InvalidOperationException>(() => dbContext.ExecuteInTransaction(ctx => ctx.Add(NewEntity("Mario"))));

            dbContext.RollbackTransaction();
        }

        [Test]
        public void Verify_ExecuteInTransaction_Throws_When_There_Are_UnsavedChanges()
        {
            IDbContext dbContext = CreateDbContext();
            dbContext.Add(NewEntity("Pending"));

            Assert.Throws<InvalidOperationException>(() => dbContext.ExecuteInTransaction(ctx => ctx.Add(NewEntity("Mario"))));

            dbContext.ClearTracker();
            Assert.That(dbContext.QueryNoTracking<TestEntity>().Count(), Is.Zero);
        }

        [Test]
        public void Verify_ExecuteInTransaction_Throws_When_Operation_IsNull()
        {
            IDbContext dbContext = CreateDbContext();

            Assert.Throws<ArgumentNullException>(() => dbContext.ExecuteInTransaction(null!));
            Assert.Throws<ArgumentNullException>(() => dbContext.ExecuteInTransaction<int>(null!));
            Assert.ThrowsAsync<ArgumentNullException>(() => dbContext.ExecuteInTransactionAsync(null!));
            Assert.ThrowsAsync<ArgumentNullException>(() => dbContext.ExecuteInTransactionAsync<int>(null!));
        }
    }
}
