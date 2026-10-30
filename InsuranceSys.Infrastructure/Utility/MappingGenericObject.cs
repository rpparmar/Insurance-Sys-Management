using System.Collections.Concurrent;
using System.Linq.Expressions;
using System.Reflection;
using Microsoft.Data.SqlClient;

namespace InsuranceSys.Infrastructure
{
    /// <summary>
    /// Generic object mapper for SqlDataReader.
    /// Reflection is performed once per type and cached as compiled Expression-tree delegates,
    /// making subsequent mapping ~100x faster than PropertyInfo.SetValue() per row.
    /// Column ordinal lookups are also pre-built per result set rather than doing a linear scan
    /// for every property of every row (was O(properties × columns × rows)).
    /// </summary>
    public static class MappingGenericObject
    {
        // Thread-safe cache: compiled property setters keyed by Type.
        // Built once per CLR type, never evicted (bounded by the number of DTO types in the app).
        private static readonly ConcurrentDictionary<Type, PropertyMapper[]> _mapperCache = new();

        private sealed class PropertyMapper
        {
            public string Name { get; init; } = "";
            /// <summary>Fast delegate — equivalent to (instance, value) => instance.Property = (T)value</summary>
            public Action<object, object?> Setter { get; init; } = null!;
        }

        /// <summary>
        /// Builds and compiles property setter delegates for the given type.
        /// Called at most once per type thanks to ConcurrentDictionary.GetOrAdd().
        /// </summary>
        private static PropertyMapper[] BuildMappers(Type type)
        {
            return type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                .Where(p => p.CanWrite && p.GetSetMethod() != null)
                .Select(p =>
                {
                    var setMethod = p.GetSetMethod()!;
                    var instanceParam = Expression.Parameter(typeof(object), "instance");
                    var valueParam = Expression.Parameter(typeof(object), "value");

                    // Cast the boxed object back to the declaring type before calling the setter
                    var typedInstance = Expression.Convert(instanceParam, type);
                    // Convert/unbox the value to the property's actual CLR type
                    var typedValue = Expression.Convert(valueParam, p.PropertyType);
                    var call = Expression.Call(typedInstance, setMethod, typedValue);

                    var lambda = Expression.Lambda<Action<object, object?>>(call, instanceParam, valueParam);

                    return new PropertyMapper
                    {
                        Name = p.Name,
                        Setter = lambda.Compile()
                    };
                })
                .ToArray();
        }

        /// <summary>
        /// Maps all rows from a SqlDataReader into a strongly-typed list.
        /// Reflection is cached; column lookup is O(1) via pre-built ordinal dictionary.
        /// </summary>
        public static List<T> MapToList<T>(SqlDataReader reader) where T : new()
        {
            var mappers = _mapperCache.GetOrAdd(typeof(T), BuildMappers);
            var results = new List<T>();

            // Build column → ordinal map once per result set (not once per property per row).
            // Old code did a linear scan of all columns for every property of every row:
            // O(properties × columns × rows). New approach is O(columns) setup + O(1) per lookup.
            var columnOrdinals = BuildColumnOrdinals(reader);

            while (reader.Read())
            {
                var item = new T();
                foreach (var mapper in mappers)
                {
                    if (columnOrdinals.TryGetValue(mapper.Name, out var ordinal)
                        && !reader.IsDBNull(ordinal))
                    {
                        mapper.Setter(item, reader.GetValue(ordinal));
                    }
                }
                results.Add(item);
            }

            return results;
        }

        /// <summary>
        /// Maps the first row from a SqlDataReader into a single strongly-typed object.
        /// Reflection is cached; column lookup is O(1) via pre-built ordinal dictionary.
        /// </summary>
        public static T MapToObject<T>(SqlDataReader reader) where T : new()
        {
            var mappers = _mapperCache.GetOrAdd(typeof(T), BuildMappers);
            var item = new T();

            var columnOrdinals = BuildColumnOrdinals(reader);

            while (reader.Read())
            {
                foreach (var mapper in mappers)
                {
                    if (columnOrdinals.TryGetValue(mapper.Name, out var ordinal)
                        && !reader.IsDBNull(ordinal))
                    {
                        mapper.Setter(item, reader.GetValue(ordinal));
                    }
                }
            }

            return item;
        }

        /// <summary>
        /// Builds a case-insensitive column-name → ordinal lookup dictionary.
        /// O(FieldCount) to build, then O(1) per lookup.
        /// </summary>
        private static Dictionary<string, int> BuildColumnOrdinals(SqlDataReader reader)
        {
            var dict = new Dictionary<string, int>(reader.FieldCount, StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < reader.FieldCount; i++)
                dict[reader.GetName(i)] = i;
            return dict;
        }

        /// <summary>
        /// Extension method — retained for backward compatibility with any call sites that use it directly.
        /// Use BuildColumnOrdinals + ordinal lookup instead where performance matters.
        /// </summary>
        public static bool HasColumn(this SqlDataReader reader, string columnName)
        {
            for (int i = 0; i < reader.FieldCount; i++)
            {
                if (reader.GetName(i).Equals(columnName, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
            return false;
        }
    }
}
