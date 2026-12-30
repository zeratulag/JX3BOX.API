using System;
using System.Globalization;
using System.Text;

namespace JX3BOX.API.Internal
{
    /// <summary>按加入顺序拼接查询字符串；值按 UTF-8 只编码一次，参数名保持原大小写。</summary>
    internal sealed class QueryStringBuilder
    {
        private readonly StringBuilder builder = new StringBuilder();

        public QueryStringBuilder Add(string name, string value)
        {
            if (value == null)
            {
                return this;
            }

            builder.Append(builder.Length == 0 ? '?' : '&');
            builder.Append(name).Append('=').Append(Uri.EscapeDataString(value));
            return this;
        }

        public QueryStringBuilder Add(string name, int? value)
        {
            return value.HasValue ? Add(name, value.Value.ToString(CultureInfo.InvariantCulture)) : this;
        }

        public QueryStringBuilder Add(string name, int value)
        {
            return Add(name, value.ToString(CultureInfo.InvariantCulture));
        }

        public override string ToString()
        {
            return builder.ToString();
        }
    }
}
