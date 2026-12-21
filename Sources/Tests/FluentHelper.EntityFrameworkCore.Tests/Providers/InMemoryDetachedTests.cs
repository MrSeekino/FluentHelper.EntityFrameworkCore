using FluentHelper.EntityFrameworkCore.InMemory;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Providers
{
    [TestFixture]
    public class InMemoryDetachedTests
    {
        private static readonly string[] _checkArray = ["Luigi", "Mario"];

        public class CodeEntity
        {
            public string Code { get; set; } = string.Empty;
            public string Name { get; set; } = string.Empty;
        }

        public class OrderLine
        {
            public int OrderId { get; set; }
            public int LineNumber { get; set; }
            public string Product { get; set; } = string.Empty;
        }

        public class KeylessEntity
        {
            public string Name { get; set; } = string.Empty;
        }

        private readonly Guid _marioId = Guid.NewGuid();
        private readonly Guid _luigiId = Guid.NewGuid();

        private IDbContext _dbContext = null!;

        [SetUp]
        public void SetUp()
        {
            ServiceCollection serviceCollection = new();
            serviceCollection.AddInMemoryContext();
            _dbContext = serviceCollection.BuildServiceProvider().GetRequiredService<IDbContext>();

            InMemoryProviderExtensions.AddMemoryContextSupportTo<TestEntity>(
            [
                new TestEntity { Id = _marioId, Name = "Mario", Description = "red" },
                new TestEntity { Id = _luigiId, Name = "Luigi", Description = "green" },
            ]);
        }

        [TearDown]
        public void TearDown()
        {
            InMemoryProviderExtensions.ClearMemoryContext();
        }

        [Test]
        public void Verify_Find_Uses_ConventionKey()
        {
            TestEntity added = new() { Id = Guid.NewGuid(), Name = "Peach" };
            _dbContext.Add(added);

            Assert.That(_dbContext.Find<TestEntity>(_marioId)!.Name, Is.EqualTo("Mario"));
            Assert.That(_dbContext.Find<TestEntity>(added.Id), Is.SameAs(added));
            Assert.That(_dbContext.Find<TestEntity>(Guid.NewGuid()), Is.Null);
        }

        [Test]
        public async Task Verify_FindAsync_Works_With_Key_And_CancellationToken()
        {
            using (CancellationTokenSource cancellationTokenSource = new())
            {
                Assert.That((await _dbContext.FindAsync<TestEntity>(_luigiId, cancellationTokenSource.Token))!.Name, Is.EqualTo("Luigi"));
                Assert.That((await _dbContext.FindAsync<TestEntity>([_marioId], cancellationTokenSource.Token))!.Name, Is.EqualTo("Mario"));
                Assert.That(await _dbContext.FindAsync<TestEntity>(Guid.NewGuid()), Is.Null);
            }
        }

        [Test]
        public void Verify_Update_Replaces_Item_With_SameKey_On_SaveChanges()
        {
            _dbContext.Update(new TestEntity { Id = _marioId, Name = "Super Mario", Description = "blue" });

            Assert.That(_dbContext.Find<TestEntity>(_marioId)!.Name, Is.EqualTo("Mario"));
            Assert.That(_dbContext.SaveChanges(), Is.EqualTo(1));

            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(2));
            Assert.That(_dbContext.Find<TestEntity>(_marioId)!.Name, Is.EqualTo("Super Mario"));
        }

        [Test]
        public void Verify_UpdateRange_Replaces_Items()
        {
            _dbContext.UpdateRange(
            [
                new TestEntity { Id = _marioId, Name = "Mario", Description = "1" },
                new TestEntity { Id = _luigiId, Name = "Luigi", Description = "2" },
            ]);

            Assert.That(_dbContext.SaveChanges(), Is.EqualTo(2));
            Assert.That(_dbContext.Query<TestEntity>().OrderBy(e => e.Description).Select(e => e.Description), Is.EqualTo(["1", "2"]));
        }

        [Test]
        public void Verify_Update_Of_MissingItem_Throws_On_SaveChanges()
        {
            _dbContext.Update(new TestEntity { Id = Guid.NewGuid(), Name = "Nobody" });

            Assert.Throws<InvalidOperationException>(() => _dbContext.SaveChanges());
        }

        [Test]
        public void Verify_Attach_Replaces_Item_With_SameKey()
        {
            TestEntity detached = new() { Id = _marioId, Name = "Mario", Description = "red" };

            _dbContext.Attach(detached);
            detached.Name = "Super Mario";

            Assert.That(_dbContext.Find<TestEntity>(_marioId), Is.SameAs(detached));
            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(2));
        }

        [Test]
        public void Verify_AttachRange_Replaces_Items()
        {
            TestEntity mario = new() { Id = _marioId, Name = "Mario" };
            TestEntity luigi = new() { Id = _luigiId, Name = "Luigi" };

            _dbContext.AttachRange([mario, luigi]);

            Assert.That(_dbContext.Find<TestEntity>(_marioId), Is.SameAs(mario));
            Assert.That(_dbContext.Find<TestEntity>(_luigiId), Is.SameAs(luigi));
        }

        [Test]
        public void Verify_Remove_Of_DetachedItem_Uses_Key()
        {
            _dbContext.Remove(new TestEntity { Id = _luigiId });

            Assert.That(_dbContext.SaveChanges(), Is.EqualTo(1));
            Assert.That(_dbContext.Query<TestEntity>().Select(e => e.Name), Is.EqualTo(["Mario"]));
        }

        [Test]
        public void Verify_Entry_IsNotSupported()
        {
            Assert.Throws<NotSupportedException>(() => _dbContext.Entry(new TestEntity()));
        }

        [Test]
        public void Verify_Custom_KeySelector_IsUsed()
        {
            InMemoryProviderExtensions.AddMemoryContextSupportTo<CodeEntity>([new CodeEntity { Code = "A", Name = "first" }], e => e.Code);

            _dbContext.Update(new CodeEntity { Code = "A", Name = "updated" });
            _dbContext.SaveChanges();

            Assert.That(_dbContext.Find<CodeEntity>("A")!.Name, Is.EqualTo("updated"));
            Assert.That(_dbContext.Find<CodeEntity>("B"), Is.Null);
        }

        [Test]
        public async Task Verify_CompositeKey_IsUsed()
        {
            InMemoryProviderExtensions.AddMemoryContextSupportTo<OrderLine>(
            [
                new OrderLine { OrderId = 1, LineNumber = 1, Product = "apple" },
                new OrderLine { OrderId = 1, LineNumber = 2, Product = "pear" },
            ], e => (e.OrderId, e.LineNumber));

            Assert.That(_dbContext.Find<OrderLine>(1, 2)!.Product, Is.EqualTo("pear"));
            Assert.That((await _dbContext.FindAsync<OrderLine>([1, 1]))!.Product, Is.EqualTo("apple"));
            Assert.That(_dbContext.Find<OrderLine>(2, 1), Is.Null);
        }

        [Test]
        public void Verify_Type_Without_Key_Works_As_Before()
        {
            KeylessEntity item = new() { Name = "keyless" };
            InMemoryProviderExtensions.AddMemoryContextSupportTo<KeylessEntity>([item]);

            _dbContext.Update(item);
            _dbContext.Remove(item);
            _dbContext.SaveChanges();

            Assert.That(_dbContext.Query<KeylessEntity>(), Is.Empty);
            InvalidOperationException? exception = Assert.Throws<InvalidOperationException>(() => _dbContext.Find<KeylessEntity>("keyless"));
            Assert.That(exception!.Message, Does.Contain("KeylessEntityId"));
        }

        [Test]
        public void Verify_Rollback_Without_SaveChanges_Keeps_InitialData()
        {
            _dbContext.BeginTransaction();
            _dbContext.Add(new TestEntity { Id = Guid.NewGuid(), Name = "Peach" });
            _dbContext.RollbackTransaction();

            Assert.That(_dbContext.Query<TestEntity>().Select(e => e.Name).OrderBy(n => n), Is.EqualTo(_checkArray));
        }

        [Test]
        public void Verify_Rollback_Undoes_All_SaveChanges_Of_The_Transaction()
        {
            _dbContext.BeginTransaction();

            _dbContext.Add(new TestEntity { Id = Guid.NewGuid(), Name = "Peach" });
            _dbContext.SaveChanges();
            _dbContext.Update(new TestEntity { Id = _marioId, Name = "Super Mario" });
            _dbContext.SaveChanges();
            _dbContext.Attach(new TestEntity { Id = _luigiId, Name = "Attached Luigi" });

            _dbContext.RollbackTransaction();

            List<string> names = _dbContext.Query<TestEntity>().Select(e => e.Name).OrderBy(n => n).ToList();
            Assert.That(names, Is.EqualTo(_checkArray));
        }

        [Test]
        public void Verify_ExecuteInTransaction_RollsBack_To_InitialData()
        {
            Assert.Throws<InvalidOperationException>(() => _dbContext.ExecuteInTransaction(ctx =>
            {
                ctx.Add(new TestEntity { Id = Guid.NewGuid(), Name = "Peach" });
                throw new InvalidOperationException("business error");
            }));

            Assert.That(_dbContext.Query<TestEntity>().Count(), Is.EqualTo(2));
        }
    }
}
