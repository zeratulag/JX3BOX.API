using System;
using System.Globalization;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API.Internal
{
    /// <summary>JSON 读取与类型转换。只在字段语义允许时接受数字字符串。</summary>
    internal static class JsonRead
    {
        /// <summary>解析 JSON 正文，保留日期字符串原文，不把额外文本静默忽略。</summary>
        public static JToken Parse(Uri endpoint, string json)
        {
            if (json == null)
            {
                throw new Jx3BoxResponseException("响应正文为空：" + endpoint, endpoint);
            }

            try
            {
                using (var reader = new JsonTextReader(new StringReader(json)))
                {
                    reader.DateParseHandling = DateParseHandling.None;
                    var token = JToken.ReadFrom(reader);
                    if (reader.Read())
                    {
                        throw new Jx3BoxResponseException("响应包含多余内容，不是有效的单个 JSON 值：" + endpoint, endpoint);
                    }

                    return token;
                }
            }
            catch (JsonException ex)
            {
                throw new Jx3BoxResponseException("响应不是合法的 JSON：" + endpoint, endpoint, ex);
            }
        }

        public static bool IsNull(JToken token)
        {
            return token == null || token.Type == JTokenType.Null || token.Type == JTokenType.Undefined;
        }

        public static bool TryInt32(JToken token, out int value)
        {
            value = 0;
            if (IsNull(token))
            {
                return false;
            }

            try
            {
                switch (token.Type)
                {
                    case JTokenType.Integer:
                        {
                            var raw = token.Value<long>();
                            if (raw < int.MinValue || raw > int.MaxValue)
                            {
                                return false;
                            }

                            value = (int)raw;
                            return true;
                        }

                    case JTokenType.Float:
                        {
                            var raw = token.Value<double>();
                            if (double.IsNaN(raw) || double.IsInfinity(raw) || raw < int.MinValue || raw > int.MaxValue)
                            {
                                return false;
                            }

                            if (Math.Truncate(raw) != raw)
                            {
                                return false;
                            }

                            value = (int)raw;
                            return true;
                        }

                    case JTokenType.String:
                        {
                            var text = ((string)token).Trim();
                            if (text.Length == 0)
                            {
                                return false;
                            }

                            return int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
                        }

                    default:
                        return false;
                }
            }
            catch (OverflowException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        public static bool TryDouble(JToken token, out double value)
        {
            value = 0;
            if (IsNull(token))
            {
                return false;
            }

            try
            {
                switch (token.Type)
                {
                    case JTokenType.Integer:
                    case JTokenType.Float:
                        value = token.Value<double>();
                        return true;

                    case JTokenType.String:
                        {
                            var text = ((string)token).Trim();
                            if (text.Length == 0)
                            {
                                return false;
                            }

                            return double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
                        }

                    default:
                        return false;
                }
            }
            catch (OverflowException)
            {
                return false;
            }
            catch (FormatException)
            {
                return false;
            }
        }

        /// <summary>读取整数，缺失或空值返回 null；存在但不是有效整数时抛响应异常。</summary>
        public static int? OptionalInt(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                return null;
            }

            if (token.Type == JTokenType.String && string.IsNullOrWhiteSpace((string)token))
            {
                return null;
            }

            int value;
            if (!TryInt32(token, out value))
            {
                throw new Jx3BoxResponseException("字段 " + field + " 不是有效整数：" + endpoint, endpoint);
            }

            return value;
        }

        /// <summary>读取必需整数，缺失或无效时抛响应异常。</summary>
        public static int RequiredInt(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                throw new Jx3BoxResponseException("缺少必需字段 " + field + "：" + endpoint, endpoint);
            }

            int value;
            if (!TryInt32(token, out value))
            {
                throw new Jx3BoxResponseException("字段 " + field + " 不是有效整数：" + endpoint, endpoint);
            }

            return value;
        }

        public static double? OptionalDouble(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                return null;
            }

            if (token.Type == JTokenType.String && string.IsNullOrWhiteSpace((string)token))
            {
                return null;
            }

            double value;
            if (!TryDouble(token, out value))
            {
                throw new Jx3BoxResponseException("字段 " + field + " 不是有效数值：" + endpoint, endpoint);
            }

            return value;
        }

        public static string OptionalString(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                return null;
            }

            if (token.Type != JTokenType.String)
            {
                throw new Jx3BoxResponseException("字段 " + field + " 应为字符串：" + endpoint, endpoint);
            }

            return (string)token;
        }

        /// <summary>读取字符串或数字并转为字符串，例如附魔的 UIID 可能是部位文字或数字。</summary>
        public static string OptionalStringOrNumber(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                return null;
            }

            if (token.Type == JTokenType.String)
            {
                return (string)token;
            }

            if (token.Type == JTokenType.Integer || token.Type == JTokenType.Float)
            {
                return Convert.ToString(((JValue)token).Value, CultureInfo.InvariantCulture);
            }

            throw new Jx3BoxResponseException("字段 " + field + " 应为字符串或数字：" + endpoint, endpoint);
        }

        public static DateTimeOffset? OptionalDateTimeOffset(JObject obj, string field, Uri endpoint)
        {
            var token = obj[field];
            if (IsNull(token))
            {
                return null;
            }

            string text;
            if (token.Type == JTokenType.String)
            {
                text = (string)token;
            }
            else if (token.Type == JTokenType.Date)
            {
                return new DateTimeOffset(token.Value<DateTime>());
            }
            else
            {
                throw new Jx3BoxResponseException("字段 " + field + " 应为时间字符串：" + endpoint, endpoint);
            }

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            DateTimeOffset value;
            if (!DateTimeOffset.TryParse(text, CultureInfo.InvariantCulture, DateTimeStyles.None, out value))
            {
                throw new Jx3BoxResponseException("字段 " + field + " 不是有效时间：" + endpoint, endpoint);
            }

            return value;
        }

        /// <summary>读取图标 ID：支持数字与数字字符串；缺失、空白、null、0 或负数视为没有可用图标。</summary>
        public static int? ReadIconId(JToken token)
        {
            if (IsNull(token))
            {
                return null;
            }

            if (token.Type == JTokenType.String && string.IsNullOrWhiteSpace((string)token))
            {
                return null;
            }

            int value;
            if (!TryInt32(token, out value))
            {
                return null;
            }

            return value > 0 ? (int?)value : null;
        }
    }
}
