using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbContextSqlTests
    {
        private const string SqlInjection = "x' OR '1'='1";

        public class TestEntityDto
        {
            public string Name { get; set; } = string.Empty;
            public string Description { get; set; } = string.Empty;
        }

        private string _dbFile = string.Empty;
        private ServiceProvider _serviceProvider = null!;
        private IDbContext _dbContext = null!;

        [SetUp]
        public void SetUp()
        {
            _dbFile = Path.Combine(Path.GetTempPath(), $"fluenthelper-sql-{Guid.NewGuid():N}.db");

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
                new TestEntity { Id = Guid.NewGuid(), Name = "Mario", Description = "red" },
                new TestEntity { Id = Guid.NewGuid(), Name = "Luigi", Description = "green" },
            ]);
            _dbContext.SaveChanges();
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

        [Test]
        public void Verify_FromSql_Returns_MatchingEntities()
        {
            string name = "Mario";

            List<TestEntity> result = _dbContext.FromSql<TestEntity>($"SELECT * FROM Test WHERE Name = {name}").ToList();

            Assert.That(result.Select(e => e.Description), Is.EqualTo(["red"]));
        }

        [Test]
        public void Verify_FromSql_IsComposable_WithLinq()
        {
            string description = "green";

            List<string> result = _dbContext.FromSql<TestEntity>($"SELECT * FROM Test WHERE Description = {description}")
                .Where(e => e.Name.StartsWith('L'))
                .Select(e => e.Name)
                .ToList();

            Assert.That(result, Is.EqualTo(["Luigi"]));
        }

        [Test]
        public void Verify_FromSql_Sends_InterpolatedValues_AsParameters()
        {
            Assert.That(_dbContext.FromSql<TestEntity>($"SELECT * FROM Test WHERE Name = {SqlInjection}").Count(), Is.Zero);

            // The same query built by concatenation returns every row: this is what FromSql prevents
            Assert.That(_dbContext.FromSqlRaw<TestEntity>("SELECT * FROM Test WHERE Name = '" + SqlInjection + "'").Count(), Is.EqualTo(2));
        }

        [Test]
        public void Verify_SqlQuery_Maps_UnmappedType()
        {
            string name = "Luigi";

            List<TestEntityDto> result = _dbContext.SqlQuery<TestEntityDto>($"SELECT Name, Description FROM Test WHERE Name = {name}").ToList();

            Assert.That(result, Has.Count.EqualTo(1));
            Assert.That(result[0].Name, Is.EqualTo("Luigi"));
            Assert.That(result[0].Description, Is.EqualTo("green"));
        }

        [Test]
        public void Verify_SqlQuery_Maps_ScalarType()
        {
            string name = "Mario";

            int count = _dbContext.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM Test WHERE Name = {name}").Single();

            Assert.That(count, Is.EqualTo(1));
            Assert.That(_dbContext.SqlQuery<int>($"SELECT COUNT(*) AS Value FROM Test WHERE Name = {SqlInjection}").Single(), Is.Zero);
        }

        [Test]
        public void Verify_SqlQueryRaw_Maps_ScalarType_WithParameters()
        {
            List<string> names = _dbContext.SqlQueryRaw<string>("SELECT Name AS Value FROM Test WHERE Description = {0}", "red").ToList();

            Assert.That(names, Is.EqualTo(["Mario"]));
        }

        [Test]
        public void Verify_ExecuteSql_Updates_Rows_WithParameters()
        {
            string name = "Mario";
            string description = "it's me";

            int affected = _dbContext.ExecuteSql($"UPDATE Test SET Description = {description} WHERE Name = {name}");

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_dbContext.QueryNoTracking<TestEntity>().Single(e => e.Name == "Mario").Description, Is.EqualTo("it's me"));
            Assert.That(_dbContext.ExecuteSql($"UPDATE Test SET Description = 'x' WHERE Name = {SqlInjection}"), Is.Zero);
        }

        [Test]
        public async Task Verify_ExecuteSqlAsync_Updates_Rows_WithParameters()
        {
            string name = "Luigi";
            string description = "mamma mia";

            int affected = await _dbContext.ExecuteSqlAsync($"UPDATE Test SET Description = {description} WHERE Name = {name}");

            Assert.That(affected, Is.EqualTo(1));
            Assert.That(_dbContext.QueryNoTracking<TestEntity>().Single(e => e.Name == "Luigi").Description, Is.EqualTo("mamma mia"));
            Assert.That(await _dbContext.ExecuteSqlAsync($"DELETE FROM Test WHERE Name = {SqlInjection}"), Is.Zero);
            Assert.That(_dbContext.QueryNoTracking<TestEntity>().Count(), Is.EqualTo(2));
        }
    }
}
