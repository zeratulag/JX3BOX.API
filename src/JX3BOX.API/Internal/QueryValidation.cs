using System;

namespace JX3BOX.API.Internal
{
    internal static class QueryValidation
    {
        public static void RequireNonNull(object value, string paramName)
        {
            if (value == null)
            {
                throw new ArgumentNullException(paramName);
            }
        }

        public static void RequirePositive(int value, string paramName, string message)
        {
            if (value <= 0)
            {
                throw new ArgumentOutOfRangeException(paramName, value, message);
            }
        }

        public static void RequireNonNegative(int value, string paramName, string message)
        {
            if (value < 0)
            {
                throw new ArgumentOutOfRangeException(paramName, value, message);
            }
        }

        public static void RequirePositiveIfPresent(int? value, string paramName, string message)
        {
            if (value.HasValue && value.Value <= 0)
            {
                throw new ArgumentOutOfRangeException(paramName, value.Value, message);
            }
        }

        public static void RequireNonEmpty(string value, string paramName, string message)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException(message, paramName);
            }
        }
    }
}
