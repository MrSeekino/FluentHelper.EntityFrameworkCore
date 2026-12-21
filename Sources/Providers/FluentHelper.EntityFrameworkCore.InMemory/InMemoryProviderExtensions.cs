using FluentHelper.EntityFrameworkCore.Common;
using FluentHelper.EntityFrameworkCore.InMemory.DbMemory;
using Microsoft.Extensions.DependencyInjection;

namespace FluentHelper.EntityFrameworkCore.InMemory
{
    public static class InMemoryProviderExtensions
    {
        /// <summary>
        /// Add a custom InMemory context using NSubstitute
        /// </summary>
        /// <param name="serviceCollection"></param>
        /// <returns></returns>
        public static IServiceCollection AddInMemoryContext(this IServiceCollection serviceCollection)
        {
            DbMemoryContext dbMemoryContext = DbMemoryContext.GetOrCreate();
            serviceCollection.AddFluentDbContext(dbMemoryContext.DbContext);

            return serviceCollection;
        }

        /// <summary>
        /// Add support to a specified model on the InMemory context
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="initialData">the initial data the model should have</param>
        public static void AddMemoryContextSupportTo<T>(IEnumerable<T>? initialData = null) where T : class
        {
            DbMemoryContext dbMemoryContext = DbMemoryContext.GetOrCreate();
            dbMemoryContext.AddSupportTo(initialData);
        }

        /// <summary>
        /// Add the support to the specified T Model, specifying how to get the key of its items.
        /// The key is used by Find, and by Update, Attach and Remove of items not read from the context (e.g. received from outside).
        /// Without a key selector the key is a property named "Id" or "&lt;TypeName&gt;Id", like in EntityFramework.
        /// For composite keys return a tuple: AddMemoryContextSupportTo(data, e =&gt; (e.OrderId, e.LineNumber))
        /// </summary>
        /// <typeparam name="T"></typeparam>
        /// <param name="initialData">the items initially in memory</param>
        /// <param name="keySelector">returns the key of an item</param>
        /// <exception cref="ArgumentNullException"></exception>
        public static void AddMemoryContextSupportTo<T>(IEnumerable<T>? initialData, Func<T, object?> keySelector) where T : class
        {
            ArgumentNullException.ThrowIfNull(keySelector);

            DbMemoryContext dbMemoryContext = DbMemoryContext.GetOrCreate();
            dbMemoryContext.AddSupportTo(initialData, keySelector);
        }

        /// <summary>
        /// Dispose the current InMemory context
        /// </summary>
        public static void ClearMemoryContext()
        {
            DbMemoryContext dbMemoryContext = DbMemoryContext.GetOrCreate();
            dbMemoryContext.Dispose();
        }
    }
}