using FluentHelper.EntityFrameworkCore.InMemory;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Linq;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Providers
{
    [TestFixture]
    public class InMemoryTransactionTests
    {
        private IDbContext _dbContext = null!;

        [SetUp]
        public void SetUp()
        {
            var serviceCollection = new ServiceCollection();
            serviceCollection.AddInMemoryContext();
            InMemoryProviderExtensions.AddMemoryContextSupportTo<TestEntity>();

            _dbContext = serviceCollection.BuildServiceProvider().GetRequiredService<IDbContext>();
        }

        [TearDown]
        public void TearDown()
        {
            InMemoryProviderExtensions.ClearMemoryContext();
        }

        private static TestEntity NewEntity(string name) => new() { Id = Guid.NewGuid(), Name = name, Description = name };

        [Test]
        public void Verify_ExecuteInTransaction_Saves_And_Commits()
        {
            bool transactionOpenInside = false;

            _dbContext.ExecuteInTransaction(ctx =>
            {
                transactionOpenInside = ctx.IsTransactionOpen();
                ctx.Add(NewEntity("Mario"));
            });

            Assert.That(transactionOpenInside, Is.True);
            Assert.That(_dbContext.IsTransactionOpen(), Is.False);
            Assert.That(_dbContext.Query<TestEntity>().Select(e => e.Name), Is.EqualTo(new[] { "Mario" }));
        }

        [Test]
        public void Verify_ExecuteInTransaction_RollsBack_When_OperationThrows()
        {
            Assert.Throws<InvalidOperationException>(() => _dbContext.ExecuteInTransaction(ctx =>
            {
                ctx.Add(NewEntity("Mario"));
                ctx.SaveChanges();
                throw new InvalidOperationException("business error");
            }));

            Assert.That(_dbContext.IsTransactionOpen(), Is.False);
            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.Zero);
        }

        [Test]
        public void Verify_ExecuteInTransaction_Returns_Result()
        {
            string name = _dbContext.ExecuteInTransaction(ctx =>
            {
                ctx.Add(NewEntity("Luigi"));
                return "Luigi";
            });

            Assert.That(name, Is.EqualTo("Luigi"));
            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task Verify_ExecuteInTransactionAsync_Commits_And_Returns_Result()
        {
            int value = await _dbContext.ExecuteInTransactionAsync(async (ctx, cancellationToken) =>
            {
                await ctx.AddAsync(NewEntity("Mario"), cancellationToken);
                return 42;
            });

            Assert.That(value, Is.EqualTo(42));
            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(1));
        }

        [Test]
        public void Verify_ExecuteInTransactionAsync_RollsBack_When_OperationThrows()
        {
            Assert.ThrowsAsync<InvalidOperationException>(() => _dbContext.ExecuteInTransactionAsync(async (ctx, cancellationToken) =>
            {
                await ctx.AddAsync(NewEntity("Mario"), cancellationToken);
                throw new InvalidOperationException("business error");
            }));

            Assert.That(_dbContext.IsTransactionOpen(), Is.False);
            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.Zero);
        }
    }
}
