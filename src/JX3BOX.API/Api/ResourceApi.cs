using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>游戏资源查询：物品、物品合并表批量查询、技能与 Buff。</summary>
    public sealed class ResourceApi
    {
        private static readonly string[] MergedFields = { "id", "Name", "IconID" };
        // SDK 沿用 2026-12-30 对 /resource/std/item_merged 批量核对装备时的每批数量，服务上限未知。
        private const int MergedBatchSize = 80;

        private static readonly HashSet<string> KnownResources = new HashSet<string>(StringComparer.Ordinal)
        {
            "item", "item_merged", "equipdb", "armor", "weapon", "trinket", "equipset",
            "skill", "buff", "other", "enchant", "doodad", "quest", "achievement"
        };

        private readonly ApiHttp http;
        private readonly Jx3BoxClientOptions options;

        internal ResourceApi(ApiHttp http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        /// <summary>按物品总表 ID 读取物品信息。</summary>
        /// <param name="itemId">正数物品总表 ID（对应 ItemID，不是 IdKey）。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<ItemInfo> GetItemAsync(int itemId, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(itemId, nameof(itemId), "物品 ID 必须为正整数。");

            var uri = new Uri(Endpoints.NodeBase + "resource/std/item." + itemId.ToString(CultureInfo.InvariantCulture));
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var obj = ExpectSingleObject(uri, JsonRead.Parse(uri, text), "ItemID", itemId);
            return new ItemInfo(
                JsonRead.RequiredInt(obj, "ItemID", uri),
                JsonRead.OptionalString(obj, "Name", uri),
                JsonRead.ReadIconId(obj["IconID"]),
                obj);
        }

        /// <summary>批量查询 item_merged，返回实际命中的记录；先去重，每批 80 个。</summary>
        /// <param name="ids">5_、6_、7_、8_ 前缀的复合标识集合。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<IReadOnlyList<MergedItem>> GetItemsMergedAsync(
            IEnumerable<string> ids,
            CancellationToken cancellationToken = default)
        {
            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            var unique = new List<string>();
            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var id in ids)
            {
                ValidateMergedId(id);
                if (seen.Add(id))
                {
                    unique.Add(id);
                }
            }

            if (unique.Count == 0)
            {
                return new MergedItem[0];
            }

            var mergedUri = new Uri(Endpoints.NodeBase + "resource/std/item_merged");
            var result = new List<MergedItem>();

            for (var offset = 0; offset < unique.Count; offset += MergedBatchSize)
            {
                var count = Math.Min(MergedBatchSize, unique.Count - offset);
                var batch = unique.GetRange(offset, count);
                var rows = await PostResourceAsync("item_merged", batch, MergedFields, cancellationToken).ConfigureAwait(false);
                var allowed = new HashSet<string>(batch, StringComparer.Ordinal);

                foreach (var row in rows)
                {
                    var obj = row as JObject;
                    if (obj == null)
                    {
                        throw new Jx3BoxResponseException("批量响应元素应为对象：" + mergedUri, mergedUri);
                    }

                    var idToken = obj["id"];
                    var id = idToken != null && idToken.Type == JTokenType.String ? (string)idToken : null;
                    if (string.IsNullOrEmpty(id))
                    {
                        throw new Jx3BoxResponseException("批量响应记录缺少字符串字段 id：" + mergedUri, mergedUri);
                    }

                    if (!allowed.Contains(id))
                    {
                        throw new Jx3BoxResponseException("批量响应包含未请求的标识 " + id + "：" + mergedUri, mergedUri);
                    }

                    result.Add(new MergedItem(
                        id,
                        JsonRead.OptionalString(obj, "Name", mergedUri),
                        JsonRead.ReadIconId(obj["IconID"]),
                        obj));
                }
            }

            return result;
        }

        /// <summary>按技能 ID 与等级读取技能，保留服务实际返回的等级。</summary>
        /// <param name="id">正数技能 ID。</param>
        /// <param name="level">等级，≥ 0。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<SkillInfo> GetSkillAsync(int id, int level, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(id, nameof(id), "技能 ID 必须为正整数。");
            QueryValidation.RequireNonNegative(level, nameof(level), "技能等级不能为负数。");

            var uri = new Uri(
                Endpoints.NodeBase + "resource/std/skill." +
                id.ToString(CultureInfo.InvariantCulture) + "_" + level.ToString(CultureInfo.InvariantCulture));
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var obj = ExpectSingleObject(uri, JsonRead.Parse(uri, text), "SkillID", id);
            return new SkillInfo(
                JsonRead.RequiredInt(obj, "SkillID", uri),
                JsonRead.OptionalInt(obj, "Level", uri),
                JsonRead.OptionalString(obj, "Name", uri),
                JsonRead.ReadIconId(obj["IconID"]),
                obj);
        }

        /// <summary>按 Buff ID 与等级读取 Buff，ID 与等级必须共同匹配。</summary>
        /// <param name="id">正数 Buff ID。</param>
        /// <param name="level">等级，≥ 0。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<BuffInfo> GetBuffAsync(int id, int level, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(id, nameof(id), "Buff ID 必须为正整数。");
            QueryValidation.RequireNonNegative(level, nameof(level), "Buff 等级不能为负数。");

            var uri = new Uri(
                Endpoints.NodeBase + "resource/std/buff." +
                id.ToString(CultureInfo.InvariantCulture) + "_" + level.ToString(CultureInfo.InvariantCulture));
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var obj = ExpectSingleObject(uri, JsonRead.Parse(uri, text), "BuffID", id);
            var actualLevel = JsonRead.RequiredInt(obj, "Level", uri);
            if (actualLevel != level)
            {
                throw new Jx3BoxResponseException(
                    "字段 Level 不匹配：请求 " + level.ToString(CultureInfo.InvariantCulture) +
                    "，响应 " + actualLevel.ToString(CultureInfo.InvariantCulture) + "：" + uri,
                    uri);
            }

            return new BuffInfo(
                JsonRead.RequiredInt(obj, "BuffID", uri),
                actualLevel,
                JsonRead.OptionalString(obj, "Name", uri),
                JsonRead.ReadIconId(obj["IconID"]),
                obj);
        }

        /// <summary>内部通用资源查询：按 JSON 解析响应（对象、数组或标量）。</summary>
        internal async Task<JToken> QueryResourceAsync(
            string resource,
            string key,
            string projection,
            CancellationToken cancellationToken)
        {
            var uri = BuildResourceUri(resource, key, projection);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
            return JsonRead.Parse(uri, text);
        }

        /// <summary>内部通用资源查询：返回原始文本正文（例如 item.555.Name）。</summary>
        internal async Task<string> QueryResourceTextAsync(
            string resource,
            string key,
            string projection,
            CancellationToken cancellationToken)
        {
            var uri = BuildResourceUri(resource, key, projection);
            return await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
        }

        /// <summary>内部通用批量 POST 查询，返回归一化为对象列表的响应并保留重复行。</summary>
        internal async Task<IReadOnlyList<JToken>> PostResourceAsync(
            string resource,
            IReadOnlyList<string> ids,
            IReadOnlyList<string> fields,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrEmpty(resource) || !KnownResources.Contains(resource))
            {
                throw new ArgumentException("未知的资源类型：" + resource, nameof(resource));
            }

            if (ids == null)
            {
                throw new ArgumentNullException(nameof(ids));
            }

            if (fields == null)
            {
                throw new ArgumentNullException(nameof(fields));
            }

            var uri = new Uri(Endpoints.NodeBase + "resource/std/" + resource);
            var body = BuildBatchBody(ids, fields);
            var text = await http.PostJsonForStringAsync(uri, body, options.MaxContentBytes, cancellationToken).ConfigureAwait(false);
            var token = JsonRead.Parse(uri, text);

            if (token is JObject)
            {
                return new JToken[] { token };
            }

            var array = token as JArray;
            if (array == null)
            {
                throw new Jx3BoxResponseException("批量响应应为对象或数组：" + uri, uri);
            }

            var list = new List<JToken>(array.Count);
            foreach (var item in array)
            {
                if (!(item is JObject))
                {
                    throw new Jx3BoxResponseException("批量响应元素应为对象：" + uri, uri);
                }

                list.Add(item);
            }

            return list;
        }

        private static JObject ExpectSingleObject(Uri uri, JToken token, string idField, int requestedId)
        {
            var array = token as JArray;
            if (array != null)
            {
                if (array.Count == 0)
                {
                    throw new Jx3BoxNotFoundException("未找到请求的资源：" + uri, uri, 200, null);
                }

                JObject match = null;
                foreach (var item in array)
                {
                    var obj = item as JObject;
                    if (obj == null)
                    {
                        throw new Jx3BoxResponseException("响应数组元素应为对象：" + uri, uri);
                    }

                    int id;
                    if (!JsonRead.TryInt32(obj[idField], out id))
                    {
                        throw new Jx3BoxResponseException("字段 " + idField + " 缺失或不是有效整数：" + uri, uri);
                    }

                    if (id == requestedId && match == null)
                    {
                        match = obj;
                    }
                }

                if (match == null)
                {
                    throw new Jx3BoxNotFoundException("未找到请求的资源：" + uri, uri, 200, null);
                }

                return match;
            }

            var single = token as JObject;
            if (single == null)
            {
                throw new Jx3BoxResponseException("响应应为 JSON 对象或数组：" + uri, uri);
            }

            int actualId;
            if (!JsonRead.TryInt32(single[idField], out actualId))
            {
                throw new Jx3BoxResponseException("字段 " + idField + " 缺失或不是有效整数：" + uri, uri);
            }

            if (actualId != requestedId)
            {
                throw new Jx3BoxResponseException(
                    "字段 " + idField + " 不匹配：请求 " + requestedId + "，响应 " + actualId + "：" + uri,
                    uri);
            }

            return single;
        }

        private static string BuildBatchBody(IReadOnlyList<string> ids, IReadOnlyList<string> fields)
        {
            var idsArray = new JArray();
            foreach (var id in ids)
            {
                idsArray.Add(id);
            }

            var fieldsArray = new JArray();
            foreach (var field in fields)
            {
                fieldsArray.Add(field);
            }

            var body = new JObject
            {
                ["ids"] = idsArray,
                ["fields"] = fieldsArray
            };

            return body.ToString(Formatting.None);
        }

        private static void ValidateMergedId(string id)
        {
            if (id == null)
            {
                throw new ArgumentException("复合标识不能为 null。", "ids");
            }

            if (id.Length < 3 || id[1] != '_')
            {
                throw new ArgumentException("复合标识格式应为 <5|6|7|8>_<正整数>：" + id, "ids");
            }

            var prefix = id[0];
            if (prefix != '5' && prefix != '6' && prefix != '7' && prefix != '8')
            {
                throw new ArgumentException("复合标识前缀必须为 5_、6_、7_ 或 8_：" + id, "ids");
            }

            int value;
            if (!int.TryParse(id.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out value) || value <= 0)
            {
                throw new ArgumentException("复合标识格式应为 <5|6|7|8>_<正整数>：" + id, "ids");
            }
        }

        private static Uri BuildResourceUri(string resource, string key, string projection)
        {
            if (string.IsNullOrEmpty(resource) || !KnownResources.Contains(resource))
            {
                throw new ArgumentException("未知的资源类型：" + resource, nameof(resource));
            }

            var path = Endpoints.NodeBase + "resource/std/" + resource + "." + EscapeBracketList(key, nameof(key));
            if (projection != null)
            {
                path += "." + EscapeBracketList(projection, nameof(projection));
            }

            return new Uri(path);
        }

        private static string EscapeBracketList(string text, string paramName)
        {
            if (string.IsNullOrEmpty(text))
            {
                throw new ArgumentException("资源键或投影不能为空。", paramName);
            }

            var builder = new StringBuilder(text.Length + 4);
            if (text[0] == '[')
            {
                if (text.Length < 3 || text[text.Length - 1] != ']')
                {
                    throw new ArgumentException("列表格式应以 [ 开始、以 ] 结束：" + text, paramName);
                }

                builder.Append("%5B");
                var inner = text.Substring(1, text.Length - 2);
                var parts = inner.Split(',');
                for (var i = 0; i < parts.Length; i++)
                {
                    ValidateToken(parts[i], text, paramName);
                    if (i > 0)
                    {
                        builder.Append(',');
                    }

                    builder.Append(parts[i]);
                }

                builder.Append("%5D");
                return builder.ToString();
            }

            ValidateToken(text, text, paramName);
            return text;
        }

        private static void ValidateToken(string token, string whole, string paramName)
        {
            if (string.IsNullOrEmpty(token))
            {
                throw new ArgumentException("资源键或投影格式无效：" + whole, paramName);
            }

            foreach (var c in token)
            {
                var isAsciiLetter = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
                var isAsciiDigit = c >= '0' && c <= '9';
                if (!isAsciiLetter && !isAsciiDigit && c != '_')
                {
                    throw new ArgumentException("资源键或投影格式无效：" + whole, paramName);
                }
            }
        }
    }
}
