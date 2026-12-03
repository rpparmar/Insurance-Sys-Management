using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace InsuranceSys.Infrastructure.Helper
{
    public static class GetValues
    {
        /// <summary>
        /// Returns the stored value when the key exists and the value is a <typeparamref name="T"/>; otherwise returns <paramref name="defaultValue"/>.
        /// </summary>
        public static T? GetValueOrDefault<T>(ImmutableDictionary<string, object> dict, string key, T? defaultValue = default)
        {
            if (dict != null && dict.TryGetValue(key, out var value))
            {
                if (value is T typedValue)
                    return typedValue;
            }
            return defaultValue; // Return default if key not found or type mismatch
        }
    }
}
