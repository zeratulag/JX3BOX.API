using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>附魔与五彩石查询。</summary>
    public sealed class EnchantApi
    {
        private readonly ApiHttp http;
        private readonly Jx3BoxClientOptions options;

        internal EnchantApi(ApiHttp http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        /// <summary>按附魔 ID 读取大小附魔详情。</summary>
        /// <param name="id">正数附魔 ID。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Enchantment> GetAsync(int id, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(id, nameof(id), "附魔 ID 必须为正整数。");

            var qs = new QueryStringBuilder()
                .Add("client", "std")
                .Add("id", id);
            var uri = new Uri(Endpoints.NodeBase + "enchant/primary" + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var array = AsArray(uri, text);

            foreach (var token in array)
            {
                var obj = token as JObject;
                if (obj == null)
                {
                    throw new Jx3BoxResponseException("附魔数组元素应为对象：" + uri, uri);
                }

                var enchantment = MapEnchantment(obj, uri);
                if (enchantment.Id == id)
                {
                    return enchantment;
                }
            }

            throw new Jx3BoxNotFoundException("未找到附魔 " + id + "：" + uri, uri, 200, null);
        }

        /// <summary>检索大小附魔（接口根为数组）。</summary>
        /// <param name="query">查询条件，不能为 null。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<IReadOnlyList<Enchantment>> SearchAsync(
            EnchantQuery query,
            CancellationToken cancellationToken = default)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            var qs = new QueryStringBuilder()
                .Add("client", "std");
            if (query.Position.HasValue)
            {
                qs.Add("position", (int)query.Position.Value);
            }

            if (!string.IsNullOrWhiteSpace(query.Search))
            {
                qs.Add("search", query.Search);
            }

            qs.Add("subtype", query.Subtype);

            var uri = new Uri(Endpoints.NodeBase + "enchant/primary" + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
            var array = AsArray(uri, text);

            var result = new List<Enchantment>(array.Count);
            foreach (var token in array)
            {
                var obj = token as JObject;
                if (obj == null)
                {
                    throw new Jx3BoxResponseException("附魔数组元素应为对象：" + uri, uri);
                }

                result.Add(MapEnchantment(obj, uri));
            }

            return result;
        }

        /// <summary>按五彩石 ID 读取详情。</summary>
        /// <param name="id">正数五彩石 ID。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Stone> GetStoneAsync(int id, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(id, nameof(id), "五彩石 ID 必须为正整数。");

            var qs = new QueryStringBuilder()
                .Add("client", "std")
                .Add("id", id);
            var uri = new Uri(Endpoints.NodeBase + "enchant/stone" + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var data = JsonRead.Parse(uri, text) as JObject;
            if (data == null)
            {
                throw new Jx3BoxResponseException("五彩石响应应为分页对象：" + uri, uri);
            }

            var page = PagedResponse.Parse(data, uri, item => MapStone(item, uri));
            foreach (var stone in page.Items)
            {
                if (stone.Id == id)
                {
                    return stone;
                }
            }

            throw new Jx3BoxNotFoundException("未找到五彩石 " + id + "：" + uri, uri, 200, null);
        }

        /// <summary>检索五彩石（接口根为分页对象）。</summary>
        /// <param name="query">查询条件，不能为 null。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Page<Stone>> SearchStonesAsync(
            StoneQuery query,
            CancellationToken cancellationToken = default)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            QueryValidation.RequirePositiveIfPresent(query.Page, nameof(StoneQuery.Page), "Page 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Per, nameof(StoneQuery.Per), "Per 必须为正整数。");

            var qs = new QueryStringBuilder()
                .Add("client", "std")
                .Add("t1", query.T1)
                .Add("t2", query.T2)
                .Add("t3", query.T3)
                .Add("level", query.Level)
                .Add("search", query.Search)
                .Add("attr", query.Attr)
                .Add("page", query.Page)
                .Add("per", query.Per);

            var uri = new Uri(Endpoints.NodeBase + "enchant/stone" + qs);
            var text = await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
            var data = JsonRead.Parse(uri, text) as JObject;
            if (data == null)
            {
                throw new Jx3BoxResponseException("五彩石响应应为分页对象：" + uri, uri);
            }

            return PagedResponse.Parse(data, uri, item => MapStone(item, uri));
        }

        private static JArray AsArray(Uri uri, string text)
        {
            var array = JsonRead.Parse(uri, text) as JArray;
            if (array == null)
            {
                throw new Jx3BoxResponseException("附魔响应应为 JSON 数组：" + uri, uri);
            }

            return array;
        }

        private static Enchantment MapEnchantment(JObject item, Uri endpoint)
        {
            return new Enchantment(
                JsonRead.RequiredInt(item, "ID", endpoint),
                JsonRead.OptionalString(item, "Name", endpoint),
                JsonRead.OptionalStringOrNumber(item, "UIID", endpoint),
                JsonRead.OptionalInt(item, "subtype", endpoint),
                JsonRead.ReadIconId(item["icon"]),
                item);
        }

        private static Stone MapStone(JObject item, Uri endpoint)
        {
            return new Stone(
                JsonRead.RequiredInt(item, "ID", endpoint),
                JsonRead.OptionalString(item, "Name", endpoint),
                JsonRead.OptionalStringOrNumber(item, "UIID", endpoint),
                JsonRead.OptionalInt(item, "stone_level", endpoint),
                JsonRead.ReadIconId(item["icon"]),
                item);
        }
    }
}
