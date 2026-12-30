using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>装备查询：按 EID 取详情与按条件检索。</summary>
    public sealed class EquipApi
    {
        private readonly ApiHttp http;
        private readonly Jx3BoxClientOptions options;

        internal EquipApi(ApiHttp http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        /// <summary>按 EID 读取单件装备。按前缀选择 weapon、armor、trinket 表并核对返回 ID。</summary>
        /// <param name="eid">装备标识，例如 6_46492；前缀仅允许 6_、7_、8_。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Equipment> GetAsync(string eid, CancellationToken cancellationToken = default)
        {
            EquipSubtype subtype;
            int id;
            ParseEid(eid, out subtype, out id);

            var qs = new QueryStringBuilder()
                .Add("client", "std")
                .Add("id", id);
            var uri = new Uri(Endpoints.NodeBase + "equip/" + PathSegment(subtype) + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var data = AsObject(uri, text);
            var page = PagedResponse.Parse(data, uri, item => MapEquipment(item, subtype, uri));

            foreach (var equipment in page.Items)
            {
                if (equipment.Id == id)
                {
                    return equipment;
                }
            }

            throw new Jx3BoxNotFoundException("未找到装备 " + eid + "：" + uri, uri, 200, null);
        }

        /// <summary>按条件检索装备，保留服务端分页元数据。</summary>
        /// <param name="query">查询条件，不能为 null；必须指定 Subtype。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Page<Equipment>> SearchAsync(EquipQuery query, CancellationToken cancellationToken = default)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            if (!query.Subtype.HasValue)
            {
                throw new ArgumentException("EquipQuery.Subtype 必须指定。", nameof(query));
            }

            QueryValidation.RequirePositiveIfPresent(query.Id, nameof(EquipQuery.Id), "Id 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Level, nameof(EquipQuery.Level), "Level 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.MinLevel, nameof(EquipQuery.MinLevel), "MinLevel 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.MaxLevel, nameof(EquipQuery.MaxLevel), "MaxLevel 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Page, nameof(EquipQuery.Page), "Page 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Per, nameof(EquipQuery.Per), "Per 必须为正整数。");

            if (query.Level.HasValue && (query.MinLevel.HasValue || query.MaxLevel.HasValue))
            {
                throw new ArgumentException("精确品级 Level 与范围 MinLevel/MaxLevel 不能同时使用。", nameof(query));
            }

            if (query.MinLevel.HasValue != query.MaxLevel.HasValue)
            {
                throw new ArgumentException("品级范围必须同时提供 MinLevel 与 MaxLevel。", nameof(query));
            }

            if (query.MinLevel.HasValue && query.MinLevel.Value > query.MaxLevel.Value)
            {
                throw new ArgumentException("MinLevel 不能大于 MaxLevel。", nameof(query));
            }

            var attr = JoinAttributeNames(query.Attr, nameof(EquipQuery.Attr));
            var exactAttr = JoinAttributeNames(query._Attr, nameof(EquipQuery._Attr));

            var subtype = query.Subtype.Value;
            var qs = new QueryStringBuilder()
                .Add("client", "std");
            if (query.Position.HasValue)
            {
                qs.Add("position", (int)query.Position.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Name))
            {
                qs.Add("name", query.Name);
            }

            qs.Add("id", query.Id)
                .Add("level", query.Level)
                .Add("min_level", query.MinLevel)
                .Add("max_level", query.MaxLevel)
                .Add("attr", attr)
                .Add("_attr", exactAttr)
                .Add("duty", query.Duty)
                .Add("pv_type", query.PvType);

            if (!string.IsNullOrWhiteSpace(query.BelongSchool))
            {
                qs.Add("BelongSchool", query.BelongSchool);
            }

            if (!string.IsNullOrWhiteSpace(query.MagicKind))
            {
                qs.Add("MagicKind", query.MagicKind);
            }

            if (!string.IsNullOrWhiteSpace(query.Pz))
            {
                qs.Add("pz", query.Pz);
            }

            qs.Add("page", query.Page)
                .Add("per", query.Per);

            var uri = new Uri(Endpoints.NodeBase + "equip/" + PathSegment(subtype) + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
            var data = AsObject(uri, text);
            return PagedResponse.Parse(data, uri, item => MapEquipment(item, subtype, uri));
        }

        private static JObject AsObject(Uri uri, string text)
        {
            var obj = JsonRead.Parse(uri, text) as JObject;
            if (obj == null)
            {
                throw new Jx3BoxResponseException("装备响应应为 JSON 对象：" + uri, uri);
            }

            return obj;
        }

        private static Equipment MapEquipment(JObject item, EquipSubtype subtype, Uri endpoint)
        {
            var id = JsonRead.RequiredInt(item, "ID", endpoint);
            var eid = ((int)subtype).ToString(CultureInfo.InvariantCulture) + "_" + id.ToString(CultureInfo.InvariantCulture);

            var iconId = JsonRead.ReadIconId(item["_IconID"]);
            if (!iconId.HasValue)
            {
                iconId = JsonRead.ReadIconId(item["IconID"]);
            }

            return new Equipment(
                id,
                eid,
                JsonRead.OptionalString(item, "Name", endpoint),
                JsonRead.OptionalInt(item, "Level", endpoint),
                JsonRead.OptionalInt(item, "UiID", endpoint),
                iconId,
                item);
        }

        private static void ParseEid(string eid, out EquipSubtype subtype, out int id)
        {
            if (eid == null)
            {
                throw new ArgumentNullException(nameof(eid));
            }

            if (eid.Length < 3 || eid[1] != '_')
            {
                throw new ArgumentException("装备标识格式应为 <前缀>_<正整数>：" + eid, nameof(eid));
            }

            switch (eid[0])
            {
                case '6':
                    subtype = EquipSubtype.Weapon;
                    break;
                case '7':
                    subtype = EquipSubtype.Armor;
                    break;
                case '8':
                    subtype = EquipSubtype.Trinket;
                    break;
                default:
                    throw new ArgumentException("装备标识前缀必须为 6_、7_ 或 8_：" + eid, nameof(eid));
            }

            if (!int.TryParse(eid.Substring(2), NumberStyles.None, CultureInfo.InvariantCulture, out id) || id <= 0)
            {
                throw new ArgumentException("装备标识格式应为 <前缀>_<正整数>：" + eid, nameof(eid));
            }
        }

        private static string PathSegment(EquipSubtype subtype)
        {
            switch (subtype)
            {
                case EquipSubtype.Weapon:
                    return "weapon";
                case EquipSubtype.Armor:
                    return "armor";
                case EquipSubtype.Trinket:
                    return "trinket";
                default:
                    throw new ArgumentOutOfRangeException(nameof(subtype), subtype, "未知的装备类别。");
            }
        }

        private static string JoinAttributeNames(IEnumerable<string> values, string paramName)
        {
            if (values == null)
            {
                return null;
            }

            var parts = new List<string>();
            foreach (var value in values)
            {
                if (value == null)
                {
                    throw new ArgumentException("属性列表不能包含 null。", paramName);
                }

                if (value.Length == 0)
                {
                    continue;
                }

                parts.Add(value);
            }

            return parts.Count == 0 ? null : string.Join(",", parts);
        }
    }
}
