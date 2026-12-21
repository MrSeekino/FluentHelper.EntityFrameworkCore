using FluentHelper.EntityFrameworkCore.InMemory;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Providers
{
    [TestFixture]
    public class InMemorySqlNotSupportedTests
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

        [Test]
        public void Verify_InterpolatedSql_IsNotSupported()
        {
            string value = "value";

            Assert.Throws<NotSupportedException>(() => _dbContext.FromSql<TestEntity>($"SELECT * FROM Test WHERE Name = {value}"));
            Assert.Throws<NotSupportedException>(() => _dbContext.SqlQuery<int>($"SELECT 1 AS Value"));
            Assert.Throws<NotSupportedException>(() => _dbContext.SqlQuery<TestEntity>($"SELECT * FROM Test"));
            Assert.Throws<NotSupportedException>(() => _dbContext.SqlQueryRaw<string>("SELECT Name AS Value FROM Test"));
            Assert.Throws<NotSupportedException>(() => _dbContext.ExecuteSql($"DELETE FROM Test WHERE Name = {value}"));
            Assert.ThrowsAsync<NotSupportedException>(async () => await _dbContext.ExecuteSqlAsync($"DELETE FROM Test WHERE Name = {value}"));
        }
    }
}
