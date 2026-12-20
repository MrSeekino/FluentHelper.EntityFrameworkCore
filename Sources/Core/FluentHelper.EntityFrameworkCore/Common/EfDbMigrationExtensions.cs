using FluentHelper.EntityFrameworkCore.Interfaces;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace FluentHelper.EntityFrameworkCore.Common
{
    /// <summary>
    /// Helpers to apply and inspect EntityFramework migrations through an IDbContext.
    /// They require a relational provider and a migrations assembly set with 'WithMigrationsAssemblyOf'
    /// </summary>
    public static class EfDbMigrationExtensions
    {
        /// <summary>
        /// Apply all the pending migrations to the database, creating it if it does not exist
        /// </summary>
        /// <param name="dbContext"></param>
        public static void Migrate(this IDbContext dbContext)
        {
            dbContext.ExecuteOnDatabase(db => db.Migrate());
        }

        /// <summary>
        /// Apply all the pending migrations to the database, creating it if it does not exist
        /// </summary>
        /// <param name="dbContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task MigrateAsync(this IDbContext dbContext, CancellationToken cancellationToken = default)
        {
            await dbContext.ExecuteOnDatabase(db => db.MigrateAsync(cancellationToken)).ConfigureAwait(false);
        }

        /// <summary>
        /// Get the ids of the migrations not yet applied to the database
        /// </summary>
        /// <param name="dbContext"></param>
        /// <returns></returns>
        public static IReadOnlyList<string> GetPendingMigrations(this IDbContext dbContext)
        {
            return dbContext.ExecuteOnDatabase(db => db.GetPendingMigrations()).ToList();
        }

        /// <summary>
        /// Get the ids of the migrations not yet applied to the database
        /// </summary>
        /// <param name="dbContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task<IReadOnlyList<string>> GetPendingMigrationsAsync(this IDbContext dbContext, CancellationToken cancellationToken = default)
        {
            return (await dbContext.ExecuteOnDatabase(db => db.GetPendingMigrationsAsync(cancellationToken)).ConfigureAwait(false)).ToList();
        }

        /// <summary>
        /// Get the ids of the migrations already applied to the database
        /// </summary>
        /// <param name="dbContext"></param>
        /// <returns></returns>
        public static IReadOnlyList<string> GetAppliedMigrations(this IDbContext dbContext)
        {
            return dbContext.ExecuteOnDatabase(db => db.GetAppliedMigrations()).ToList();
        }

        /// <summary>
        /// Get the ids of the migrations already applied to the database
        /// </summary>
        /// <param name="dbContext"></param>
        /// <param name="cancellationToken"></param>
        /// <returns></returns>
        public static async Task<IReadOnlyList<string>> GetAppliedMigrationsAsync(this IDbContext dbContext, CancellationToken cancellationToken = default)
        {
            return (await dbContext.ExecuteOnDatabase(db => db.GetAppliedMigrationsAsync(cancellationToken)).ConfigureAwait(false)).ToList();
        }
    }
}
