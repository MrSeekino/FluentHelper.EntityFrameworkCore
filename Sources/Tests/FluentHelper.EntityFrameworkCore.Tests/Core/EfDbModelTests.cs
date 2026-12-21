using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.Interfaces;
using FluentHelper.EntityFrameworkCore.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Logging;
using NSubstitute;
using NUnit.Framework;
using NUnit.Framework.Legacy;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace FluentHelper.EntityFrameworkCore.Tests.Core
{
    [TestFixture]
    public class EfDbModelTests
    {
        [Test]
        public void Verify_Configure_IsCalled_OnConfiguring()
        {
            bool funcCalled = false;

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });
            dbConfig.DbConfiguration.Returns(x => { funcCalled = true; });

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            var dbModel = new TestEfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            dbModel.OnConfiguringWrapper(contextOptBuilder);

            ClassicAssert.True(funcCalled);
        }

        [Test]
        public void Verify_CreateModel_IsCalled_OnModelCreating()
        {
            ModelBuilder modelBuilder = Substitute.For<ModelBuilder>();

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            IDbMap dbMap = Substitute.For<IDbMap>();
            dbMap.SetModelBuilder(Arg.Any<ModelBuilder>());

            var dbModel = new TestEfDbModel(loggerFactory, dbConfig, new List<IDbMap>() { dbMap });
            dbModel.OnModelCreatingWrapper(modelBuilder);

            dbMap.Received(1).SetModelBuilder(modelBuilder);
            dbMap.Received(1).Map();
        }

        [Test]
        public void Verify_DbConfiguration_IsCalledCorrectly()
        {
            bool funcCalled = false;

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });
            dbConfig.DbConfiguration.Returns(x => { funcCalled = true; });

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            ClassicAssert.True(funcCalled);
        }

        [Test]
        public void Verify_DbProvider_IsCalledCorrectly()
        {
            bool funcCalled = false;

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { }).AndDoes(x =>
            {
                funcCalled = true;
            });

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            ClassicAssert.True(funcCalled);
        }

        [Test]
        public void Verify_LogTo_IsCalledCorrectly()
        {
            Action<LogLevel, EventId, string> logAction = (x, y, z) => { };

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });
            dbConfig.LogAction.Returns(logAction);

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            contextOptBuilder.Received(1).LogTo(Arg.Any<Func<EventId, LogLevel, bool>>(), Arg.Any<Action<EventData>>());
        }

        [TestCase(true)]
        [TestCase(false)]
        public void Verify_EnableSensitiveDataLogging_IsCalledCorrectly(bool enableSensitivityDataLogging)
        {
            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });
            dbConfig.EnableSensitiveDataLogging.Returns(enableSensitivityDataLogging);

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            if (enableSensitivityDataLogging)
                contextOptBuilder.Received(1).EnableSensitiveDataLogging(true);
            else
                contextOptBuilder.DidNotReceive().EnableSensitiveDataLogging(true);
        }

        [Test]
        public void Verify_CreateModel_WorksProperly()
        {
            ModelBuilder modelBuilder = Substitute.For<ModelBuilder>();

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(x => { });

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            IDbMap dbMap = Substitute.For<IDbMap>();
            dbMap.SetModelBuilder(Arg.Any<ModelBuilder>());

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>() { dbMap });
            dbModel.CreateModel(modelBuilder);

            dbMap.Received(1).SetModelBuilder(modelBuilder);
            dbMap.Received(1).Map();
        }

        [Test]
        public void Verify_CreateModel_Throws_Without_DbProviderConfiguration()
        {
            ModelBuilder moedlBuilder = Substitute.For<ModelBuilder>();

            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(null);

            DbContextOptionsBuilder contextOptBuilder = Substitute.For<DbContextOptionsBuilder>();
            contextOptBuilder.IsConfigured.Returns(false);

            IDbMap mockDbMap = Substitute.For<IDbMap>();

            var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>() { mockDbMap });
            Assert.Throws<InvalidOperationException>(() => dbModel.Configure(contextOptBuilder));
        }

        [Test]
        public void Verify_MigrationsAssembly_IsApplied_ToRelationalProvider()
        {
            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(o => o.UseSqlServer("Server=.;Database=Test"));
            dbConfig.MigrationsAssembly.Returns(typeof(EfDbModelTests).Assembly);

            var contextOptBuilder = new DbContextOptionsBuilder();

            var dbModel = new EfDbModel(Substitute.For<ILoggerFactory>(), dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            RelationalOptionsExtension relationalExtension = contextOptBuilder.Options.Extensions.OfType<RelationalOptionsExtension>().Single();
            Assert.That(relationalExtension.MigrationsAssembly, Is.EqualTo(typeof(EfDbModelTests).Assembly.GetName().Name));
        }

        [Test]
        public void Verify_MigrationsAssembly_IsNotChanged_When_NotSpecified()
        {
            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(o => o.UseSqlServer("Server=.;Database=Test", s => s.MigrationsAssembly("FromProviderOptions")));
            dbConfig.MigrationsAssembly.Returns((Assembly?)null);

            var contextOptBuilder = new DbContextOptionsBuilder();

            var dbModel = new EfDbModel(Substitute.For<ILoggerFactory>(), dbConfig, new List<IDbMap>());
            dbModel.Configure(contextOptBuilder);

            RelationalOptionsExtension relationalExtension = contextOptBuilder.Options.Extensions.OfType<RelationalOptionsExtension>().Single();
            Assert.That(relationalExtension.MigrationsAssembly, Is.EqualTo("FromProviderOptions"));
        }

        [Test]
        public void Verify_MigrationsAssembly_Throws_When_Provider_IsNotRelational()
        {
            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(o => { });
            dbConfig.MigrationsAssembly.Returns(typeof(EfDbModelTests).Assembly);

            var dbModel = new EfDbModel(Substitute.For<ILoggerFactory>(), dbConfig, new List<IDbMap>());

            Assert.Throws<InvalidOperationException>(() => dbModel.Configure(new DbContextOptionsBuilder()));
        }

        [Test]
        public void Verify_ILogger_Receives_ConstantTemplate_Message_And_EventId()
        {
            var logger = new CapturingLogger();
            ILoggerFactory loggerFactory = Substitute.For<ILoggerFactory>();
            loggerFactory.CreateLogger(Arg.Any<string>()).Returns(logger);

            IDbConfig dbConfig = Substitute.For<IDbConfig>();
            dbConfig.DbProvider.Returns(o => o.UseSqlite("Data Source=:memory:"));
            dbConfig.LogAction.Returns((Action<LogLevel, EventId, string>?)null);

            using var dbModel = new EfDbModel(loggerFactory, dbConfig, new List<IDbMap>());
            _ = dbModel.Model;

            CapturingLogger.Entry contextInitialized = logger.Entries.Single(e => e.EventId.Id == CoreEventId.ContextInitialized.Id);
            Assert.That(contextInitialized.OriginalFormat, Is.EqualTo(EfDbModel.LogMessageTemplate));
            Assert.That(contextInitialized.Message, Does.Contain("initialized 'EfDbModel'"));
            Assert.That(contextInitialized.FormattedMessage, Is.EqualTo(contextInitialized.Message));
            Assert.That(logger.Entries.Select(e => e.OriginalFormat).Distinct(), Is.EquivalentTo([EfDbModel.LogMessageTemplate]));
        }

        private sealed class CapturingLogger : ILogger
        {
            public sealed record Entry(LogLevel LogLevel, EventId EventId, string? OriginalFormat, string? Message, string FormattedMessage);

            public List<Entry> Entries { get; } = [];

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

            public bool IsEnabled(LogLevel logLevel) => true;

            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            {
                IReadOnlyList<KeyValuePair<string, object?>> values = state as IReadOnlyList<KeyValuePair<string, object?>> ?? [];
                string? Get(string key) => values.FirstOrDefault(v => v.Key == key).Value?.ToString();

                Entries.Add(new Entry(logLevel, eventId, Get("{OriginalFormat}"), Get("Message"), formatter(state, exception)));
            }
        }
    }
}
