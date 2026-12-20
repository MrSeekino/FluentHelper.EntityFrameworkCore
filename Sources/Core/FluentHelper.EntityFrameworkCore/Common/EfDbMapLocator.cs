using FluentHelper.EntityFrameworkCore.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace FluentHelper.EntityFrameworkCore.Common
{
    internal static class EfDbMapLocator
    {
        /// <summary>
        /// Find all the concrete classes implementing IDbMap in the specified assemblies
        /// </summary>
        public static List<Type> GetMapTypes(IEnumerable<Assembly> assemblies)
        {
            return assemblies.SelectMany(m => m.GetTypes()).Where(p => p.IsClass && typeof(IDbMap).IsAssignableFrom(p) && !p.IsAbstract).ToList();
        }

        /// <summary>
        /// Create a new instance (using the parameterless constructor) of every IDbMap found in the specified assemblies
        /// </summary>
        public static List<IDbMap> CreateMaps(IEnumerable<Assembly> assemblies)
        {
            return GetMapTypes(assemblies).Select(t => (IDbMap)Activator.CreateInstance(t)!).ToList();
        }
    }
}
