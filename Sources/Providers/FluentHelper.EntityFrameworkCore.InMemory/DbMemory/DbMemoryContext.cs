using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;
using NSubstitute.ClearExtensions;
using System.Linq.Expressions;

namespace FluentHelper.EntityFrameworkCore.InMemory.DbMemory
{
    internal class DbMemoryContext : IDisposable
    {
        private static DbMemoryContext? Instance { get; set; }

        private bool _hasActiveTransaction;
        private readonly Dictionary<Type, IDbDataMemory> _dataMemoryDict;
        private readonly IDbContext _fakeContext;

        public IDbContext DbContext => _fakeContext;

        public static DbMemoryContext GetOrCreate()
        {
            if (Instance == null)
                Instance = new DbMemoryContext();

            return Instance;
        }

        private DbMemoryContext()
        {
            _hasActiveTransaction = false;

            _dataMemoryDict = new Dictionary<Type, IDbDataMemory>();

            _fakeContext = Substitute.For<IDbContext>();
            _fakeContext.GetProviderName().Returns("FluentInMemory");

            _fakeContext.When(x => x.ExecuteOnDatabase(Arg.Any<Action<DatabaseFacade>>())).Throw(x => new NotSupportedException("ExecuteOnDatabase is not supported"));
            _fakeContext.When(x => x.ExecuteSqlRaw(Arg.Any<string>(), Arg.Any<object[]>())).Throw(x => new NotSupportedException("ExecuteSqlRaw is not supported"));
            _fakeContext.When(x => x.ExecuteSqlRawAsync(Arg.Any<string>(), Arg.Any<IEnumerable<object>>(), Arg.Any<CancellationToken>())).Throw(x => new NotSupportedException("ExecuteSqlRawAsync is not supported"));
            _fakeContext.When(x => x.ExecuteSqlRawAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())).Throw(x => new NotSupportedException("ExecuteSqlRawAsync is not supported"));
            _fakeContext.When(x => x.ExecuteSql(Arg.Any<FormattableString>())).Throw(x => new NotSupportedException("ExecuteSql is not supported"));
            _fakeContext.When(x => x.ExecuteSqlAsync(Arg.Any<FormattableString>(), Arg.Any<CancellationToken>())).Throw(x => new NotSupportedException("ExecuteSqlAsync is not supported"));
            _fakeContext.When(x => x.SqlQuery<Arg.AnyType>(Arg.Any<FormattableString>())).Throw(x => new NotSupportedException("SqlQuery is not supported"));
            _fakeContext.When(x => x.SqlQueryRaw<Arg.AnyType>(Arg.Any<string>(), Arg.Any<object[]>())).Throw(x => new NotSupportedException("SqlQueryRaw is not supported"));

            _fakeContext.CanConnect().Returns(true);
            _fakeContext.CanConnectAsync(Arg.Any<CancellationToken>()).Returns(true);

            _fakeContext.SaveChanges().Returns(x => SaveAllChanges());
            _fakeContext.SaveChangesAsync(Arg.Any<CancellationToken>()).Returns(x => Task.FromResult(SaveAllChanges()));

            _fakeContext.IsTransactionOpen().Returns(x => _hasActiveTransaction);
            _fakeContext.When(x => x.BeginTransaction()).Do(x =>
            {
                if (_hasActiveTransaction)
                    throw new InvalidOperationException("There is already a transaction opened");

                _hasActiveTransaction = true;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.BeginTransaction();
            });
            _fakeContext.When(x => x.BeginTransactionAsync(Arg.Any<CancellationToken>())).Do(x =>
            {
                if (_hasActiveTransaction)
                    throw new InvalidOperationException("There is already a transaction opened");

                _hasActiveTransaction = true;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.BeginTransaction();
            });

            _fakeContext.When(x => x.ExecuteOnDatabase(Arg.Any<Func<DatabaseFacade, IDbContextTransaction>>())).Do(x =>
            {
                if (_hasActiveTransaction)
                    throw new InvalidOperationException("There is already a transaction opened");

                _hasActiveTransaction = true;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.BeginTransaction();
            });

            _fakeContext.When(x => x.RollbackTransaction()).Do(x =>
            {
                if (!_hasActiveTransaction)
                    throw new InvalidOperationException("No Open Transaction found");

                _hasActiveTransaction = false;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.RollbackTransaction();
            });
            _fakeContext.When(x => x.RollbackTransactionAsync(Arg.Any<CancellationToken>())).Do(x =>
            {
                if (!_hasActiveTransaction)
                    throw new InvalidOperationException("No Open Transaction found");

                _hasActiveTransaction = false;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.RollbackTransaction();
            });

            _fakeContext.When(x => x.CommitTransaction()).Do(x =>
            {
                if (!_hasActiveTransaction)
                    throw new InvalidOperationException("No Open Transaction found");

                _hasActiveTransaction = false;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.CommitTransaction();
            });
            _fakeContext.When(x => x.CommitTransactionAsync(Arg.Any<CancellationToken>())).Do(x =>
            {
                if (!_hasActiveTransaction)
                    throw new InvalidOperationException("No Open Transaction found");

                _hasActiveTransaction = false;

                foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                    dataMemory.Value.CommitTransaction();
            });

            _fakeContext.When(x => x.ExecuteInTransaction(Arg.Any<Action<IDbContext>>())).Do(x =>
            {
                Action<IDbContext> operation = x.Arg<Action<IDbContext>>();
                ArgumentNullException.ThrowIfNull(operation);

                ExecuteInTransaction(() => operation(_fakeContext));
            });
            _fakeContext.ExecuteInTransactionAsync(Arg.Any<Func<IDbContext, CancellationToken, Task>>(), Arg.Any<CancellationToken>()).Returns(x =>
            {
                Func<IDbContext, CancellationToken, Task> operation = x.Arg<Func<IDbContext, CancellationToken, Task>>();
                ArgumentNullException.ThrowIfNull(operation);

                CancellationToken cancellationToken = x.Arg<CancellationToken>();
                return ExecuteInTransactionAsync(() => operation(_fakeContext, cancellationToken));
            });
        }

        private void ExecuteInTransaction(Action operation)
        {
            _fakeContext.BeginTransaction();

            try
            {
                operation();

                _fakeContext.SaveChanges();
                _fakeContext.CommitTransaction();
            }
            catch
            {
                RollbackIfOpen();
                throw;
            }
        }

        private async Task ExecuteInTransactionAsync(Func<Task> operation)
        {
            _fakeContext.BeginTransaction();

            try
            {
                await operation().ConfigureAwait(false);

                _fakeContext.SaveChanges();
                _fakeContext.CommitTransaction();
            }
            catch
            {
                RollbackIfOpen();
                throw;
            }
        }

        private void RollbackIfOpen()
        {
            if (_hasActiveTransaction)
                _fakeContext.RollbackTransaction();
        }

        private int SaveAllChanges()
        {
            int savedItems = 0;
            foreach (KeyValuePair<Type, IDbDataMemory> dataMemory in _dataMemoryDict)
                savedItems += dataMemory.Value.SaveChanges();

            return savedItems;
        }

        public void AddSupportTo<T>(IEnumerable<T>? initialData = null, Func<T, object?>? keySelector = null) where T : class
        {
            _dataMemoryDict.Add(typeof(T), new DbDataMemory<T>(initialData, keySelector));

            _fakeContext.When(x => x.FromSqlRaw<T>(Arg.Any<string>(), Arg.Any<object[]>())).Throw(x => new NotSupportedException("FromSqlRaw is not supported"));
            _fakeContext.When(x => x.FromSql<T>(Arg.Any<FormattableString>())).Throw(x => new NotSupportedException("FromSql is not supported"));
            _fakeContext.When(x => x.ExecuteOnDatabase(Arg.Any<Func<DatabaseFacade, T>>())).Throw(x => new NotSupportedException("ExecuteOnDatabase is not supported"));
            _fakeContext.When(x => x.ExecuteDelete(Arg.Any<Expression<Func<T, bool>>>())).Throw(x => new NotSupportedException("ExecuteDelete is not supported"));
            _fakeContext.When(x => x.ExecuteDeleteAsync(Arg.Any<Expression<Func<T, bool>>>(), Arg.Any<CancellationToken>())).Throw(x => new NotSupportedException("ExecuteDeleteAsync is not supported"));
            _fakeContext.When(x => x.ExecuteUpdate(Arg.Any<Expression<Func<T, bool>>>(), Arg.Any<Action<UpdateSettersBuilder<T>>>())).Throw(x => new NotSupportedException("ExecuteUpdate is not supported"));
            _fakeContext.When(x => x.ExecuteUpdateAsync(Arg.Any<Expression<Func<T, bool>>>(), Arg.Any<Action<UpdateSettersBuilder<T>>>(), Arg.Any<CancellationToken>())).Throw(x => new NotSupportedException("ExecuteUpdateAsync is not supported"));

            _fakeContext.Query<T>().Returns(((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).GetAll());
            _fakeContext.QueryNoTracking<T>().Returns(((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).GetAll());

            _fakeContext.When(x => x.Add(Arg.Any<T>())).Do(x =>
            {
                T argData = x.Arg<T>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Add(argData);
            });
            _fakeContext.When(x => x.AddAsync(Arg.Any<T>(), Arg.Any<CancellationToken>())).Do(x =>
            {
                T argData = x.Arg<T>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Add(argData);
            });

            _fakeContext.When(x => x.AddRange(Arg.Any<IEnumerable<T>>())).Do(x =>
            {
                IEnumerable<T> argData = x.Arg<IEnumerable<T>>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).AddRange(argData);
            });
            _fakeContext.When(x => x.AddRangeAsync(Arg.Any<IEnumerable<T>>(), Arg.Any<CancellationToken>())).Do(x =>
            {
                IEnumerable<T> argData = x.Arg<IEnumerable<T>>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).AddRange(argData);
            });

            _fakeContext.When(x => x.Remove(Arg.Any<T>())).Do(x =>
            {
                T argData = x.Arg<T>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Remove(argData);
            });
            _fakeContext.When(x => x.RemoveRange(Arg.Any<IEnumerable<T>>())).Do(x =>
            {
                IEnumerable<T> argData = x.Arg<IEnumerable<T>>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).RemoveRange(argData);
            });

            _fakeContext.When(x => x.Update(Arg.Any<T>())).Do(x =>
            {
                T argData = x.Arg<T>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Update(argData);
            });
            _fakeContext.When(x => x.UpdateRange(Arg.Any<IEnumerable<T>>())).Do(x =>
            {
                IEnumerable<T> argData = x.Arg<IEnumerable<T>>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).UpdateRange(argData);
            });

            _fakeContext.When(x => x.Attach(Arg.Any<T>())).Do(x =>
            {
                T argData = x.Arg<T>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Attach(argData);
            });
            _fakeContext.When(x => x.AttachRange(Arg.Any<IEnumerable<T>>())).Do(x =>
            {
                IEnumerable<T> argData = x.Arg<IEnumerable<T>>();
                ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).AttachRange(argData);
            });

            _fakeContext.When(x => x.Entry(Arg.Any<T>())).Throw(x => new NotSupportedException("Entry is not supported"));

            _fakeContext.Find<T>(Arg.Any<object[]>()).Returns(x => ((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Find(x.Arg<object[]>()));
            _fakeContext.FindAsync<T>(Arg.Any<object>(), Arg.Any<CancellationToken>()).Returns(x => Task.FromResult(((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Find([x.ArgAt<object>(0)])));
            _fakeContext.FindAsync<T>(Arg.Any<object[]>(), Arg.Any<CancellationToken>()).Returns(x => Task.FromResult(((IDbDataMemory<T>)_dataMemoryDict[typeof(T)]).Find(x.ArgAt<object[]>(0))));
        }

        public void AddSupportToExecuteOnDatabase<T>(DatabaseFacade databaseFacade, Action<T> callBackFunc)
        {
            if (typeof(T) == typeof(IDbContextTransaction))
                throw new ArgumentException($"{typeof(IDbContextTransaction).Name} cannot be mocked with ExecuteOnDatabase");

            _fakeContext.When(x => x.ExecuteOnDatabase(Arg.Any<Func<DatabaseFacade, T>>())).Do(x =>
            {
                Func<DatabaseFacade, T> funcResult = x.Arg<Func<DatabaseFacade, T>>();
                callBackFunc(funcResult(databaseFacade));
            });
        }

        public void Dispose()
        {
            _dataMemoryDict.Clear();
            _fakeContext.ClearSubstitute();

            Instance = null;
        }
    }
}
