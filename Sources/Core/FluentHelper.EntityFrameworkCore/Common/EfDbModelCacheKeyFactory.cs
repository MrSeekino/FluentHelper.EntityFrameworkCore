using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FluentHelper.EntityFrameworkCore.Common
{
    /// <summary>
    /// EntityFramework caches the model by context type, so every EfDbModel would use the model built for the first configuration.
    /// The configuration (mappings, conventions and model configuration) is part of the key: each configuration has its own model,
    /// built once and shared by all the contexts using it
    /// </summary>
    internal sealed class EfDbModelCacheKeyFactory : IModelCacheKeyFactory
    {
        public object Create(DbContext context, bool designTime)
        {
            if (context is EfDbModel efDbModel)
                return (context.GetType(), efDbModel.DbConfig, designTime);

            return (context.GetType(), designTime);
        }
    }
}
