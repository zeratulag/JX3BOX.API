using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P2
{
    public sealed class PzSearchTests
    {
        private const string PlanPageJson =
            "{\"code\":0,\"msg\":\"Success\",\"data\":{\"total\":1,\"per\":5,\"pages\":1,\"page\":1,\"list\":[{\"id\":1779563,\"title\":\"箭心犹在_临时\",\"client\":\"std\",\"mount\":10224,\"global_level\":50,\"status\":0,\"updated_at\":\"2026-12-30T13:45:59.000Z\"}]}}";

        [Fact]
        public async Task Q1_search_plans_builds_query_and_maps_summary()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(PlanPageJson)));
            var client = TestClient.Create(handler);

            var page = await client.Pz.SearchAsync(new PzQuery { Mount = 10224, Per = 5, Page = 1 });

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https", request.Uri.Scheme);
            Assert.Equal("cms.jx3box.com", request.Uri.Host);
            Assert.Equal("/api/cms/app/pz", request.Uri.AbsolutePath);

            var query = QueryHelper.Parse(request.Uri);
            Assert.Equal(4, query.Count);
            Assert.Contains(new KeyValuePair<string, string>("client", "std"), query);
            Assert.Contains(new KeyValuePair<string, string>("mount", "10224"), query);
            Assert.Contains(new KeyValuePair<string, string>("per", "5"), query);
            Assert.Contains(new KeyValuePair<string, string>("page", "1"), query);

            Assert.Equal(1, page.Total);
            Assert.Equal(5, page.Per);
            Assert.Equal(1, page.Pages);
            Assert.Equal(1, page.PageNumber);
            var summary = Assert.Single(page.Items);
            Assert.Equal(1779563, summary.Id);
            Assert.Equal("箭心犹在_临时", summary.Title);
            Assert.Equal("std", summary.Client);
            Assert.Equal(10224, summary.Mount);
            Assert.Equal(50, summary.GlobalLevel);
            Assert.Equal(0, summary.Status);
            Assert.Equal(new DateTimeOffset(2026, 12, 30, 13, 45, 59, TimeSpan.Zero), summary.UpdatedAt);
            Assert.DoesNotContain(summary.Raw.Properties(), p => p.Name == "overview");
        }

        [Fact]
        public async Task Q1_empty_page_keeps_metadata_and_returns_empty_items()
        {
            var json = "{\"code\":0,\"msg\":\"Success\",\"data\":{\"total\":0,\"per\":5,\"pages\":0,\"page\":1,\"list\":[]}}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(json)));
            var client = TestClient.Create(handler);

            var page = await client.Pz.SearchAsync(new PzQuery { Mount = 10224, Per = 5, Page = 1 });

            Assert.Equal(0, page.Total);
            Assert.Equal(5, page.Per);
            Assert.Equal(0, page.Pages);
            Assert.Equal(1, page.PageNumber);
            Assert.Empty(page.Items);
        }

        [Fact]
        public async Task Pz_search_default_client_is_std_and_optional_filters_are_omitted()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(PlanPageJson)));
            var client = TestClient.Create(handler);

            await client.Pz.SearchAsync(new PzQuery());

            var query = QueryHelper.Parse(Assert.Single(handler.Requests).Uri);
            Assert.Single(query);
            Assert.Contains(new KeyValuePair<string, string>("client", "std"), query);
        }
    }
}
