using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Interfaces
{
    public interface IDbContext : IDisposable
    {
        /// <summary>
        /// Get the name of the provider in use
        /// </summary>
        /// <returns></returns>
        string? GetProviderName();

        /// <summary>
        /// Get the current EF DbContext
        /// </summary>
        /// <returns></returns>
        DbContext GetContext();
        /// <summary>
        /// Dispose current EF DbContext, create a new one and returns it
        /// </summary>
        /// <returns></returns>
        DbContext CreateNewContext();

        /// <summary>
        /// Check if there is an open transaction on the DbContext
        /// </summary>
        /// <returns></returns>
        bool IsTransactionOpen();

        /// <summary>
        /// Initialize a new transaction. Throws if a transaction is already open
        /// </summary>
        /// <returns></returns>
        IDbContextTransaction BeginTransaction();
        /// <summary>
        /// Initialize a new transaction. Throws if a transaction is already open
        /// </summary>
        /// <returns></returns>
        Task<IDbContextTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Rollback the current transaction. Throws if no transaction is found
        /// </summary>
        void RollbackTransaction();
        /// <summary>
        ///  Rollback the current transaction. Throws if no transaction is found
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task RollbackTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Commit the current transaction. Throws if no transaction is found
        /// </summary>
        void CommitTransaction();
        /// <summary>
        /// Commit the current transaction. Throws if no transaction is found
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task CommitTransactionAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Execute an operation inside a transaction, using the execution strategy of the provider (e.g. EnableRetryOnFailure).
        /// Pending changes are saved and the transaction is committed when the operation completes, or rolled back if it throws.
        /// With a retrying execution strategy the whole operation is executed again after a transient failure, so do all the work
        /// (queries included) inside the operation, using the IDbContext it receives: the tracked entities are cleared before every retry.
        /// Throws InvalidOperationException if a transaction is already open or if there are changes not yet saved
        /// </summary>
        /// <param name="operation">the operation to execute</param>
        void ExecuteInTransaction(Action<IDbContext> operation);
        /// <summary>
        /// Execute an operation inside a transaction, using the execution strategy of the provider (e.g. EnableRetryOnFailure).
        /// Pending changes are saved and the transaction is committed when the operation completes, or rolled back if it throws.
        /// With a retrying execution strategy the whole operation is executed again after a transient failure, so do all the work
        /// (queries included) inside the operation, using the IDbContext it receives: the tracked entities are cleared before every retry.
        /// Throws InvalidOperationException if a transaction is already open or if there are changes not yet saved
        /// </summary>
        /// <param name="operation">the operation to execute</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task ExecuteInTransactionAsync(Func<IDbContext, CancellationToken, Task> operation, CancellationToken cancellationToken = default);

        /// <summary>
        /// Execute an operation inside a transaction and return its result. See ExecuteInTransaction(Action&lt;IDbContext&gt;)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="operation">the operation to execute</param>
        /// <returns>the result of the operation</returns>
        sealed T ExecuteInTransaction<T>(Func<IDbContext, T> operation)
        {
            ArgumentNullException.ThrowIfNull(operation);

            T result = default!;
            ExecuteInTransaction(dbContext => { result = operation(dbContext); });
            return result;
        }
        /// <summary>
        /// Execute an operation inside a transaction and return its result. See ExecuteInTransactionAsync(Func&lt;IDbContext, CancellationToken, Task&gt;, CancellationToken)
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="operation">the operation to execute</param>
        /// <param name="cancellationToken"></param>
        /// <returns>the result of the operation</returns>
        sealed async Task<T> ExecuteInTransactionAsync<T>(Func<IDbContext, CancellationToken, Task<T>> operation, CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(operation);

            T result = default!;
            await ExecuteInTransactionAsync(async (dbContext, token) => { result = await operation(dbContext, token).ConfigureAwait(false); }, cancellationToken).ConfigureAwait(false);
            return result;
        }

        /// <summary>
        /// Get an IQueryable for the specified T Model
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        IQueryable<T> Query<T>() where T : class;
        /// <summary>
        /// Get an IQueryable for the specified T Model with 'AsNoTracking' called
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <returns></returns>
        IQueryable<T> QueryNoTracking<T>() where T : class;

        /// <summary>
        /// Get an IQueryable for the specified T Model using an interpolated sql query.
        /// The interpolated values are sent as database parameters, so they are safe from sql injection:
        /// FromSql&lt;Person&gt;($"SELECT * FROM People WHERE Name = {name}")
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlQuery">the interpolated query</param>
        /// <returns></returns>
        IQueryable<T> FromSql<T>(FormattableString sqlQuery) where T : class;
        /// <summary>
        /// Get an IQueryable for the specified T Model using the specified query
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlQuery"></param>
        /// <param name="parameters"></param>
        /// <returns></returns>
        IQueryable<T> FromSqlRaw<T>(string sqlQuery, params object[] parameters) where T : class;

        /// <summary>
        /// Execute an interpolated sql query returning a type that is not mapped in the model (a dto or a scalar type).
        /// The interpolated values are sent as database parameters, so they are safe from sql injection.
        /// For scalar types the returned column must be named 'Value': SqlQuery&lt;int&gt;($"SELECT COUNT(*) AS Value FROM People")
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlQuery">the interpolated query</param>
        /// <returns></returns>
        IQueryable<T> SqlQuery<T>(FormattableString sqlQuery);
        /// <summary>
        /// Execute a raw sql query returning a type that is not mapped in the model (a dto or a scalar type).
        /// For scalar types the returned column must be named 'Value'
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="sqlQuery">the query template</param>
        /// <param name="parameters">the parameters for the query template</param>
        /// <returns></returns>
        IQueryable<T> SqlQueryRaw<T>(string sqlQuery, params object[] parameters);

        /// <summary>
        /// Add an item to the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item to be added</param>
        void Add<T>(T inputData) where T : class;
        /// <summary>
        /// Add an item to the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item to be added</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task AddAsync<T>(T inputData, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Add a set of items to the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the set of items to be added</param>
        void AddRange<T>(IEnumerable<T> inputData) where T : class;
        /// <summary>
        /// Add a set of items to the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the set of items to be added</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task AddRangeAsync<T>(IEnumerable<T> inputData, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// remove an item from the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item to be removed</param>
        void Remove<T>(T inputData) where T : class;
        /// <summary>
        /// remove a set of items from the current DbContext
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the items to be removed</param>
        void RemoveRange<T>(IEnumerable<T> inputData) where T : class;

        /// <summary>
        /// Mark an item as modified, e.g. an item received from outside the context with its key set: all its properties are updated on SaveChanges
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item to be updated</param>
        void Update<T>(T inputData) where T : class;
        /// <summary>
        /// Mark a set of items as modified: all their properties are updated on SaveChanges
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the items to be updated</param>
        void UpdateRange<T>(IEnumerable<T> inputData) where T : class;

        /// <summary>
        /// Start tracking an item as unchanged, e.g. an item received from outside the context with its key set:
        /// only the properties modified afterwards are updated on SaveChanges
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item to be attached</param>
        void Attach<T>(T inputData) where T : class;
        /// <summary>
        /// Start tracking a set of items as unchanged: only the properties modified afterwards are updated on SaveChanges
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the items to be attached</param>
        void AttachRange<T>(IEnumerable<T> inputData) where T : class;

        /// <summary>
        /// Get the change tracking information of an item: its state, the original and current values of its properties
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="inputData">the item</param>
        /// <returns></returns>
        EntityEntry<T> Entry<T>(T inputData) where T : class;

        /// <summary>
        /// Find an item by its key: it is returned from the tracked items if present, otherwise it is read from the database.
        /// Returns null if not found. For composite keys pass the values in the order of the key properties
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="keyValues">the values of the key</param>
        /// <returns></returns>
        T? Find<T>(params object[] keyValues) where T : class;
        /// <summary>
        /// Find an item by its key: it is returned from the tracked items if present, otherwise it is read from the database.
        /// Returns null if not found
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="keyValue">the value of the key</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<T?> FindAsync<T>(object keyValue, CancellationToken cancellationToken = default) where T : class;
        /// <summary>
        /// Find an item by its composite key: it is returned from the tracked items if present, otherwise it is read from the database.
        /// Returns null if not found
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="keyValues">the values of the key, in the order of the key properties</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<T?> FindAsync<T>(object[] keyValues, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Save current tracked changes on the database
        /// </summary>
        /// <returns></returns>
        int SaveChanges();
        /// <summary>
        /// Save current tracked changes on the database
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Perform a specific actions against the database
        /// </summary>
        /// <param name="actionToExecute">The action to execute</param>
        void ExecuteOnDatabase(Action<DatabaseFacade> actionToExecute);
        /// <summary>
        /// Perform a specific actions against the database and return the result
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="funcToExecute">The action to be executed</param>
        /// <returns></returns>
        T ExecuteOnDatabase<T>(Func<DatabaseFacade, T> funcToExecute);

        /// <summary>
        /// Execute a raw delete on the database
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="deletePredicate">The predicate to be used in delete statement</param>
        /// <returns></returns>
        int ExecuteDelete<T>(Expression<Func<T, bool>> deletePredicate) where T : class;
        /// <summary>
        /// Execute a raw delete on the database
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="deletePredicate">The predicate to be used in delete statement</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<int> ExecuteDeleteAsync<T>(Expression<Func<T, bool>> deletePredicate, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Execute a raw update on the database
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="updatePredicate">The predicate to be used in update statement</param>
        /// <param name="updateSetPropertyCalls">An action where all the properties call can be made</param>
        /// <returns></returns>
        int ExecuteUpdate<T>(Expression<Func<T, bool>> updatePredicate, Action<UpdateSettersBuilder<T>> updateSetPropertyCalls) where T : class;
        /// <summary>
        /// Execute a raw update on the database
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="updatePredicate">The predicate to be used in update statement</param>
        /// <param name="updateSetPropertyCalls">An action where all the properties call can be made</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<int> ExecuteUpdateAsync<T>(Expression<Func<T, bool>> updatePredicate, Action<UpdateSettersBuilder<T>> updateSetPropertyCalls, CancellationToken cancellationToken = default) where T : class;

        /// <summary>
        /// Execute a raw query against the database
        /// </summary>
        /// <param name="sqlQuery">the query template to be executed</param>
        /// <param name="parameters">the parameters for the query template</param>
        /// <returns></returns>
        int ExecuteSqlRaw(string sqlQuery, params object[] parameters);
        /// <summary>
        /// Execute a raw query against the database
        /// </summary>
        /// <param name="sqlQuery">the query template to be executed</param>
        /// <param name="parameters">the parameters for the query template</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<int> ExecuteSqlRawAsync(string sqlQuery, IEnumerable<object> parameters, CancellationToken cancellationToken = default);
        /// <summary>
        /// Execute a raw query against the database
        /// </summary>
        /// <param name="sqlQuery">the query template to be executed</param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<int> ExecuteSqlRawAsync(string sqlQuery, CancellationToken cancellationToken = default);

        /// <summary>
        /// Execute an interpolated sql command against the database.
        /// The interpolated values are sent as database parameters, so they are safe from sql injection:
        /// ExecuteSql($"UPDATE People SET Name = {name} WHERE Id = {id}")
        /// </summary>
        /// <param name="sqlQuery">the interpolated command</param>
        /// <returns>the number of affected rows</returns>
        int ExecuteSql(FormattableString sqlQuery);
        /// <summary>
        /// Execute an interpolated sql command against the database.
        /// The interpolated values are sent as database parameters, so they are safe from sql injection
        /// </summary>
        /// <param name="sqlQuery">the interpolated command</param>
        /// <param name="cancellationToken"></param>
        /// <returns>the number of affected rows</returns>
        Task<int> ExecuteSqlAsync(FormattableString sqlQuery, CancellationToken cancellationToken = default);

        /// <summary>
        /// Set the timeout for the next commands
        /// </summary>
        /// <param name="timeout"></param>
        void SetCommandTimeout(TimeSpan timeout);
        /// <summary>
        /// Clear the current status of the EF DbContext tracker
        /// </summary>
        void ClearTracker();

        /// <summary>
        /// Check if the database can be reached
        /// </summary>
        /// <returns></returns>
        bool CanConnect();
        /// <summary>
        /// Check if the database can be reached
        /// </summary>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        Task<bool> CanConnectAsync(CancellationToken cancellationToken = default);

        /// <summary>
        /// Returns the current connectionstring used by the DbContext
        /// </summary>
        /// <returns></returns>
        string? GetConnectionString();
    }
}
