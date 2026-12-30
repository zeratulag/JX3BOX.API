using System;
using System.Collections.Generic;

namespace JX3BOX.API.Tests.Support
{
    internal static class QueryHelper
    {
        public static IReadOnlyList<KeyValuePair<string, string>> Parse(Uri uri)
        {
            var query = uri.Query;
            var result = new List<KeyValuePair<string, string>>();
            if (string.IsNullOrEmpty(query))
            {
                return result;
            }

            if (query.StartsWith("?", StringComparison.Ordinal))
            {
                query = query.Substring(1);
            }

            foreach (var segment in query.Split('&'))
            {
                if (segment.Length == 0)
                {
                    continue;
                }

                var index = segment.IndexOf('=');
                var rawName = index < 0 ? segment : segment.Substring(0, index);
                var rawValue = index < 0 ? string.Empty : segment.Substring(index + 1);
                result.Add(new KeyValuePair<string, string>(
                    Uri.UnescapeDataString(rawName),
                    Uri.UnescapeDataString(rawValue)));
            }

            return result;
        }

        public static Dictionary<string, string> ToDictionary(Uri uri)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in Parse(uri))
            {
                if (!result.ContainsKey(pair.Key))
                {
                    result.Add(pair.Key, pair.Value);
                }
            }

            return result;
        }
    }
}
