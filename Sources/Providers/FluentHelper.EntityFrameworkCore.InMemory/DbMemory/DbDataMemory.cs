using Microsoft.EntityFrameworkCore.Storage;
using NSubstitute;
using System.Reflection;
using System.Runtime.CompilerServices;

[assembly: InternalsVisibleTo("FluentHelper.EntityFrameworkCore.Tests")]
namespace FluentHelper.EntityFrameworkCore.InMemory.DbMemory
{
    internal sealed class DbDataMemory<T> : IDbDataMemory<T> where T : class
    {
        private List<T> _rollbackList;
        private List<T> _finalList;

        private List<T> _addList;
        private List<T> _removeList;
        private List<T> _updateList;

        private readonly Func<T, object?>? _keySelector;

        private bool _hasActiveTransaction;
        private IDbContextTransaction _dbContectTransactionMock;

        public int AddListLength => _addList.Count;
        public int RemoveListLength => _removeList.Count;

        public DbDataMemory(IEnumerable<T>? initialData = null, Func<T, object?>? keySelector = null)
        {
            _finalList = initialData == null ? new List<T>() : initialData.ToList();

            _rollbackList = new List<T>();
            _addList = new List<T>();
            _removeList = new List<T>();
            _updateList = new List<T>();

            _keySelector = keySelector ?? FindKeyByConvention();

            _hasActiveTransaction = false;

            _dbContectTransactionMock = Substitute.For<IDbContextTransaction>();

            _dbContectTransactionMock.When(x => x.Commit()).Do(x => CommitTransaction());
            _dbContectTransactionMock.When(x => x.CommitAsync(Arg.Any<CancellationToken>())).Do(x => CommitTransaction());

            _dbContectTransactionMock.When(x => x.Rollback()).Do(x => RollbackTransaction());
            _dbContectTransactionMock.When(x => x.RollbackAsync(Arg.Any<CancellationToken>())).Do(x => RollbackTransaction());

            _dbContectTransactionMock.When(x => x.Dispose()).Do(x => RollbackTransaction(true));
        }

        public IQueryable<T> GetAll()
        {
            return _finalList.AsQueryable();
        }

        public void Add(T input)
        {
            _addList.Add(input);
        }

        public void AddRange(IEnumerable<T> inputList)
        {
            _addList.AddRange(inputList);
        }

        public void Remove(T input)
        {
            _removeList.Add(input);
        }

        public void RemoveRange(IEnumerable<T> inputList)
        {
            _removeList.AddRange(inputList);
        }

        public void Update(T input)
        {
            _updateList.Add(input);
        }

        public void UpdateRange(IEnumerable<T> inputList)
        {
            _updateList.AddRange(inputList);
        }

        public void Attach(T input)
        {
            int index = IndexOf(input);
            if (index >= 0)
                _finalList[index] = input;
        }

        public void AttachRange(IEnumerable<T> inputList)
        {
            foreach (T input in inputList)
                Attach(input);
        }

        public T? Find(object?[] keyValues)
        {
            ArgumentNullException.ThrowIfNull(keyValues);

            Func<T, object?> keySelector = _keySelector ?? throw new InvalidOperationException($"Cannot find the key of {typeof(T).Name}: add a property named 'Id' or '{typeof(T).Name}Id', or specify the key with AddMemoryContextSupportTo");

            return _addList.Concat(_finalList).FirstOrDefault(item => KeyMatches(keySelector(item), keyValues));
        }

        private int IndexOf(T item)
        {
            int index = _finalList.FindIndex(x => x.Equals(item));
            if (index >= 0 || _keySelector == null)
                return index;

            object? key = _keySelector(item);
            return _finalList.FindIndex(x => Equals(_keySelector(x), key));
        }

        private static bool KeyMatches(object? key, object?[] keyValues)
        {
            if (keyValues.Length == 1)
                return Equals(key, keyValues[0]);

            if (key is not ITuple tuple || tuple.Length != keyValues.Length)
                return false;

            for (int i = 0; i < keyValues.Length; i++)
            {
                if (!Equals(tuple[i], keyValues[i]))
                    return false;
            }

            return true;
        }

        private static Func<T, object?>? FindKeyByConvention()
        {
            PropertyInfo[] properties = typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance);

            PropertyInfo? keyProperty = properties.FirstOrDefault(p => p.CanRead && string.Equals(p.Name, "Id", StringComparison.OrdinalIgnoreCase))
                ?? properties.FirstOrDefault(p => p.CanRead && string.Equals(p.Name, typeof(T).Name + "Id", StringComparison.OrdinalIgnoreCase));

            if (keyProperty == null)
                return null;

            return item => keyProperty.GetValue(item);
        }

        public int SaveChanges()
        {
            int result = _addList.Count + _updateList.Count + _removeList.Count;

            foreach (var addItem in _addList)
            {
                if (_finalList.Any(x => x.Equals(addItem)))
                    throw new InvalidOperationException("Cannot add twice the same item");

                _finalList.Add(addItem);
            }

            foreach (var updateItem in _updateList)
            {
                int index = IndexOf(updateItem);
                if (index < 0)
                    throw new InvalidOperationException("Cannot update items that are not in the list");

                _finalList[index] = updateItem;
            }

            foreach (var removeItem in _removeList)
            {
                int index = IndexOf(removeItem);
                if (index < 0)
                    throw new InvalidOperationException("Cannot remove items that are not in the list");

                _finalList.RemoveAt(index);
            }

            _addList.Clear();
            _updateList.Clear();
            _removeList.Clear();

            return result;
        }

        public IDbContextTransaction BeginTransaction()
        {
            if (_hasActiveTransaction)
                throw new InvalidOperationException("There is already a transaction opened");

            _hasActiveTransaction = true;

            _rollbackList.Clear();
            _rollbackList.AddRange(_finalList);

            return _dbContectTransactionMock;
        }

        public void CommitTransaction()
        {
            if (!_hasActiveTransaction)
                throw new InvalidOperationException("No Open Transaction found");

            _hasActiveTransaction = false;

            _addList.Clear();
            _updateList.Clear();
            _removeList.Clear();
            _rollbackList.Clear();
        }

        public void RollbackTransaction(bool noThrow = false)
        {
            if (!_hasActiveTransaction)
            {
                if (noThrow)
                    return;

                throw new InvalidOperationException("No Open Transaction found");
            }

            _hasActiveTransaction = false;

            _finalList.Clear();
            foreach (var item in _rollbackList)
                _finalList.Add(item);

            _addList.Clear();
            _updateList.Clear();
            _removeList.Clear();
            _rollbackList.Clear();
        }
    }
}
