using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>配装方案服务：读取方案详情与公开方案列表。</summary>
    public sealed class PzApi
    {
        private readonly ApiHttp http;
        private readonly Jx3BoxClientOptions options;

        internal PzApi(ApiHttp http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        /// <summary>按方案 ID 读取公开配装方案详情。</summary>
        /// <param name="planId">正整数方案 ID。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<PzPlan> GetAsync(int planId, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(planId, nameof(planId), "方案 ID 必须为正整数。");

            var uri = new Uri(Endpoints.CmsBase + "api/cms/app/pz/" + planId.ToString(CultureInfo.InvariantCulture));
            var json = await http.GetStringAsync(uri, options.MaxContentBytes, true, cancellationToken).ConfigureAwait(false);
            var data = CmsResponse.ReadData(uri, json);
            return PzParser.ParsePlan(data, uri, planId);
        }

        /// <summary>查询公开配装方案列表。</summary>
        /// <param name="query">查询条件，不能为 null。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        public async Task<Page<PzSummary>> SearchAsync(PzQuery query, CancellationToken cancellationToken = default)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            if (string.IsNullOrWhiteSpace(query.Client))
            {
                throw new ArgumentException("Client 不能为空。", nameof(query));
            }

            QueryValidation.RequirePositiveIfPresent(query.Mount, nameof(PzQuery.Mount), "Mount 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Page, nameof(PzQuery.Page), "Page 必须为正整数。");
            QueryValidation.RequirePositiveIfPresent(query.Per, nameof(PzQuery.Per), "Per 必须为正整数。");

            var qs = new QueryStringBuilder()
                .Add("client", query.Client)
                .Add("mount", query.Mount)
                .Add("per", query.Per)
                .Add("page", query.Page);

            var uri = new Uri(Endpoints.CmsBase + "api/cms/app/pz" + qs);
            var json = await http.GetStringAsync(uri, options.MaxContentBytes, false, cancellationToken).ConfigureAwait(false);
            var data = CmsResponse.ReadData(uri, json);
            return PagedResponse.Parse(data, uri, item => ParseSummary(item, uri));
        }

        private static PzSummary ParseSummary(JObject item, Uri endpoint)
        {
            return new PzSummary(
                JsonRead.RequiredInt(item, "id", endpoint),
                JsonRead.OptionalString(item, "title", endpoint),
                JsonRead.OptionalString(item, "client", endpoint),
                JsonRead.OptionalInt(item, "mount", endpoint),
                JsonRead.OptionalInt(item, "global_level", endpoint),
                JsonRead.OptionalInt(item, "status", endpoint),
                JsonRead.OptionalDateTimeOffset(item, "updated_at", endpoint),
                item);
        }
    }
}
