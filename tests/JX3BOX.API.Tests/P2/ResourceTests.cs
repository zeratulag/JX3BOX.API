using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Newtonsoft.Json.Linq;
using Xunit;

namespace JX3BOX.API.Tests.P2
{
    public sealed class ResourceTests
    {
        private const string Item555Json =
            "{\"IdKey\":556,\"ItemID\":555,\"Name\":\"胭脂盒\",\"IconID\":251}";

        private const string EmptyPageJson =
            "{\"total\":0,\"per\":10,\"pages\":0,\"page\":1,\"list\":[]}";

        [Fact]
        public async Task Q2_item_object_and_public_GetItemAsync()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(Item555Json)));
            var client = TestClient.Create(handler);

            var item = await client.Resource.GetItemAsync(555);

            Assert.Equal(555, item.ItemId);
            Assert.Equal("胭脂盒", item.Name);
            Assert.Equal(251, item.IconId);
            Assert.Equal(556, item.Raw["IdKey"].Value<int>());
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://node.jx3box.com/resource/std/item.555", request.Uri.AbsoluteUri);
        }

        [Fact]
        public async Task Q2_item_missing_array_means_not_found_and_empty_collection()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() => client.Resource.GetItemAsync(99999999));
            Assert.Equal(200, ex.HttpStatusCode);

            var queryToken = await client.Resource.QueryResourceAsync("item", "99999999", null, CancellationToken.None);
            var array = Assert.IsType<JArray>(queryToken);
            Assert.Empty(array);
        }

        [Fact]
        public async Task Q2_projection_paths_and_response_shapes()
        {
            const string itemProjectionJson = "{\"ItemID\":555,\"Name\":\"胭脂盒\",\"IconID\":251}";
            const string twoItemsJson =
                "[{\"ItemID\":555,\"Name\":\"胭脂盒\",\"IconID\":251},{\"ItemID\":556,\"Name\":\"物品\",\"IconID\":1248}]";

            var handler = new StubHandler((req, token) =>
            {
                var path = Uri.UnescapeDataString(req.RequestUri.AbsolutePath);
                switch (path)
                {
                    case "/resource/std/item.555":
                        return Task.FromResult(Replies.Json(Item555Json));
                    case "/resource/std/item.555.Name":
                        return Task.FromResult(Replies.Text("胭脂盒", "application/json"));
                    case "/resource/std/item.555.IconID":
                        return Task.FromResult(Replies.Text("251", "application/json"));
                    case "/resource/std/item.555.[ItemID,Name,IconID]":
                        return Task.FromResult(Replies.Json(itemProjectionJson));
                    case "/resource/std/item.[555,556].IconID":
                        return Task.FromResult(Replies.Json("[251,1248]"));
                    case "/resource/std/item.[555,556].[ItemID,Name,IconID]":
                        return Task.FromResult(Replies.Json(twoItemsJson));
                    case "/resource/std/item.[555,99999999].[ItemID,Name,IconID]":
                        return Task.FromResult(Replies.Json(itemProjectionJson));
                    case "/resource/std/item.99999999":
                        return Task.FromResult(Replies.Json("[]"));
                    default:
                        throw new InvalidOperationException("Unexpected path: " + path);
                }
            });
            var client = TestClient.Create(handler);
            var ct = CancellationToken.None;

            var single = await client.Resource.QueryResourceAsync("item", "555", null, ct);
            var singleObj = Assert.IsType<JObject>(single);
            Assert.Equal(555, singleObj["ItemID"].Value<int>());

            var text = await client.Resource.QueryResourceTextAsync("item", "555", "Name", ct);
            Assert.Equal("胭脂盒", text);

            var scalar = await client.Resource.QueryResourceAsync("item", "555", "IconID", ct);
            Assert.IsType<JValue>(scalar);
            Assert.Equal(251, scalar.Value<int>());

            var projected = await client.Resource.QueryResourceAsync("item", "555", "[ItemID,Name,IconID]", ct);
            var projectedObj = Assert.IsType<JObject>(projected);
            Assert.Equal(3, projectedObj.Count);
            Assert.Equal("胭脂盒", projectedObj["Name"].Value<string>());

            var scalars = await client.Resource.QueryResourceAsync("item", "[555,556]", "IconID", ct);
            var scalarArray = Assert.IsType<JArray>(scalars);
            Assert.Equal(new[] { 251, 1248 }, scalarArray.Select(t => t.Value<int>()).ToArray());

            var objects = await client.Resource.QueryResourceAsync("item", "[555,556]", "[ItemID,Name,IconID]", ct);
            var objectArray = Assert.IsType<JArray>(objects);
            Assert.Equal(2, objectArray.Count);
            Assert.Equal(556, objectArray[1]["ItemID"].Value<int>());

            var oneHit = await client.Resource.QueryResourceAsync("item", "[555,99999999]", "[ItemID,Name,IconID]", ct);
            Assert.IsType<JObject>(oneHit);

            var empty = await client.Resource.QueryResourceAsync("item", "99999999", null, ct);
            Assert.Empty(Assert.IsType<JArray>(empty));

            Assert.Equal(8, handler.Requests.Count);
            Assert.Contains(
                handler.Requests,
                r => Uri.UnescapeDataString(r.Uri.AbsolutePath) == "/resource/std/item.[555,556].IconID");
            Assert.Contains(
                handler.Requests,
                r => Uri.UnescapeDataString(r.Uri.AbsolutePath) == "/resource/std/item.[555,556].[ItemID,Name,IconID]");
        }

        [Fact]
        public async Task Q2_object_query_with_non_json_body_is_response_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Text("胭脂盒", "text/plain")));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                client.Resource.QueryResourceAsync("item", "555", null, CancellationToken.None));
        }

        [Fact]
        public async Task Q2_item_id_mismatch_is_response_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"IdKey\":556,\"ItemID\":556,\"Name\":\"别的物品\",\"IconID\":1}")));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Resource.GetItemAsync(555));
        }

        [Theory]
        [InlineData("0")]
        [InlineData("\"\"")]
        [InlineData("\"  \"")]
        [InlineData("null")]
        [InlineData("\"abc\"")]
        public async Task Q2_invalid_item_icon_values_become_null(string iconToken)
        {
            var json = "{\"ItemID\":555,\"Name\":\"胭脂盒\",\"IconID\":" + iconToken + "}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(json)));
            var client = TestClient.Create(handler);

            var item = await client.Resource.GetItemAsync(555);
            Assert.Null(item.IconId);
            Assert.Equal("胭脂盒", item.Name);
        }

        [Fact]
        public async Task Q3_merged_post_body_dedupe_and_key_mapping()
        {
            const string response =
                "[{\"id\":\"8_51662\",\"Name\":\"蜀月御厨戒指·刀功\",\"IconID\":1231}," +
                "{\"id\":\"6_44280\",\"Name\":\"对影阎罗·魉\",\"IconID\":26005}," +
                "{\"id\":\"7_111502\",\"Name\":\"崩窟护手\",\"IconID\":5882}]";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(response)));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(
                new[] { "6_44280", "7_111502", "6_44280", "8_51662" });

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://node.jx3box.com/resource/std/item_merged", request.Uri.AbsoluteUri);
            Assert.Equal("application/json", request.MediaType);
            Assert.Equal(
                "{\"ids\":[\"6_44280\",\"7_111502\",\"8_51662\"],\"fields\":[\"id\",\"Name\",\"IconID\"]}",
                request.Body);

            Assert.Equal(3, items.Count);
            Assert.Equal(new[] { "8_51662", "6_44280", "7_111502" }, items.Select(i => i.Id).ToArray());
            Assert.Equal("蜀月御厨戒指·刀功", items[0].Name);
            Assert.Equal(1231, items[0].IconId);
            Assert.Equal(26005, items[1].IconId);
            Assert.Equal(5882, items[2].IconId);
        }

        [Fact]
        public async Task Q3_single_object_response_is_normalized_to_collection()
        {
            const string single = "{\"id\":\"6_44280\",\"Name\":\"对影阎罗·魉\",\"IconID\":26005}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(single)));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(new[] { "6_44280", "7_99999999" });

            var item = Assert.Single(items);
            Assert.Equal("6_44280", item.Id);
            Assert.Equal("对影阎罗·魉", item.Name);
            Assert.Equal(26005, item.IconId);
        }

        [Fact]
        public async Task Q3_duplicate_rows_in_response_are_preserved()
        {
            const string duplicates =
                "[{\"id\":\"6_44280\",\"Name\":\"甲\",\"IconID\":1}," +
                "{\"id\":\"6_44280\",\"Name\":\"乙\",\"IconID\":2}]";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(duplicates)));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(new[] { "6_44280" });

            Assert.Equal(2, items.Count);
            Assert.Equal("甲", items[0].Name);
            Assert.Equal("乙", items[1].Name);
            Assert.Equal("6_44280", items[1].Id);
        }

        [Fact]
        public async Task Q3_empty_response_returns_empty_collection()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(new[] { "6_44280", "7_111502" });

            Assert.Empty(items);
        }

        [Fact]
        public async Task Q3_unknown_key_in_response_is_rejected()
        {
            const string response =
                "[{\"id\":\"6_44280\",\"Name\":\"对影阎罗·魉\",\"IconID\":26005}," +
                "{\"id\":\"5_99999\",\"Name\":\"未请求\",\"IconID\":1}]";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(response)));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                client.Resource.GetItemsMergedAsync(new[] { "6_44280" }));
            Assert.Contains("5_99999", ex.Message);
        }

        [Fact]
        public async Task Q3_missing_key_is_not_fabricated()
        {
            const string response = "{\"id\":\"6_44280\",\"Name\":\"对影阎罗·魉\",\"IconID\":26005}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(response)));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(new[] { "6_44280", "7_111502", "8_51662" });

            Assert.Single(items);
            Assert.Equal("6_44280", items[0].Id);
        }

        [Fact]
        public async Task Q3_empty_input_returns_empty_without_request()
        {
            var handler = new StubHandler((req, token) => throw new InvalidOperationException("不应发送请求"));
            var client = TestClient.Create(handler);

            var items = await client.Resource.GetItemsMergedAsync(new string[0]);

            Assert.Empty(items);
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Q3_batching_splits_at_80()
        {
            var ids79 = Enumerable.Range(1, 79).Select(i => "6_" + (1000 + i)).ToArray();
            var ids80 = Enumerable.Range(1, 80).Select(i => "6_" + (1000 + i)).ToArray();
            var ids81 = Enumerable.Range(1, 81).Select(i => "6_" + (1000 + i)).ToArray();

            Assert.Equal(1, await CountRequestsAsync(ids79));
            Assert.Equal(1, await CountRequestsAsync(ids80));
            Assert.Equal(2, await CountRequestsAsync(ids81));

            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var client = TestClient.Create(handler);
            await client.Resource.GetItemsMergedAsync(ids81);

            var first = JObject.Parse(handler.Requests[0].Body);
            var second = JObject.Parse(handler.Requests[1].Body);
            Assert.Equal(80, ((JArray)first["ids"]).Count);
            Assert.Single((JArray)second["ids"]);
            Assert.Equal("6_1081", (string)second["ids"][0]);
        }

        private static async Task<int> CountRequestsAsync(IEnumerable<string> ids)
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var client = TestClient.Create(handler);
            await client.Resource.GetItemsMergedAsync(ids);
            return handler.Requests.Count;
        }

        [Fact]
        public async Task Q4_skill_keeps_actual_level_and_icon_string()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":47037,\"Level\":1,\"Name\":\"贯革梨花\",\"IconID\":\"28351\"}")));
            var client = TestClient.Create(handler);

            var skill = await client.Resource.GetSkillAsync(47037, 0);

            Assert.Equal(47037, skill.SkillId);
            Assert.Equal(1, skill.Level);
            Assert.Equal("贯革梨花", skill.Name);
            Assert.Equal(28351, skill.IconId);
            Assert.Equal(
                "https://node.jx3box.com/resource/std/skill.47037_0",
                Assert.Single(handler.Requests).Uri.AbsoluteUri);
        }

        [Fact]
        public async Task Q4_skill_zero_and_missing_level_are_preserved()
        {
            var zeroHandler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":3098,\"Level\":0,\"Name\":\"穿心弩\",\"IconID\":3178}")));
            var zeroClient = TestClient.Create(zeroHandler);
            var zeroSkill = await zeroClient.Resource.GetSkillAsync(3098, 15);
            Assert.Equal(0, zeroSkill.Level);
            Assert.Equal(3178, zeroSkill.IconId);

            var emptyHandler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":3098,\"Level\":\"\",\"Name\":\"穿心弩\",\"IconID\":\"\"}")));
            var emptyClient = TestClient.Create(emptyHandler);
            var emptySkill = await emptyClient.Resource.GetSkillAsync(3098, 15);
            Assert.Null(emptySkill.Level);
            Assert.Null(emptySkill.IconId);

            var missingHandler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":3098,\"Name\":\"穿心弩\"}")));
            var missingSkill = await TestClient.Create(missingHandler).Resource.GetSkillAsync(3098, 15);
            Assert.Null(missingSkill.Level);
            Assert.Null(missingSkill.IconId);
        }

        [Fact]
        public async Task Q4_skill_id_mismatch_and_empty_array()
        {
            var mismatch = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":99999,\"Level\":1,\"Name\":\"别的技能\",\"IconID\":\"1\"}")));
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                TestClient.Create(mismatch).Resource.GetSkillAsync(47037, 0));

            var empty = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(empty).Resource.GetSkillAsync(47037, 0));
            Assert.Equal(200, ex.HttpStatusCode);
        }

        [Fact]
        public async Task Q4_skill_invalid_icon_and_multiple_rows()
        {
            var invalidIcon = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"SkillID\":47037,\"Level\":1,\"Name\":\"贯革梨花\",\"IconID\":\"abc\"}")));
            var skill = await TestClient.Create(invalidIcon).Resource.GetSkillAsync(47037, 0);
            Assert.Null(skill.IconId);
            Assert.Equal(47037, skill.SkillId);

            var multiple = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("[{\"SkillID\":47037,\"Level\":1,\"Name\":\"贯革梨花\",\"IconID\":\"28351\"}," +
                             "{\"SkillID\":47037,\"Level\":2,\"Name\":\"贯革梨花\",\"IconID\":\"28351\"}]")));
            var first = await TestClient.Create(multiple).Resource.GetSkillAsync(47037, 0);
            Assert.Equal(1, first.Level);
        }

        [Fact]
        public async Task Q4_internal_post_preserves_duplicate_skill_rows_and_empty_fields()
        {
            const string response =
                "[{\"SkillID\":47037,\"Level\":1,\"Name\":\"贯革梨花\",\"IconID\":\"28351\"}," +
                "{\"SkillID\":47037,\"Level\":1,\"Name\":\"贯革梨花\",\"IconID\":\"\"}," +
                "{\"SkillID\":47037,\"Level\":2,\"Name\":\"贯革梨花\",\"IconID\":null}]";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(response)));
            var client = TestClient.Create(handler);

            var rows = await client.Resource.PostResourceAsync(
                "skill",
                new[] { "47037_0" },
                new[] { "SkillID", "Level", "IconID", "Name" },
                CancellationToken.None);

            Assert.Equal(3, rows.Count);
            Assert.Equal(1, rows[0]["Level"].Value<int>());
            Assert.Equal("", rows[1]["IconID"].Value<string>());
            Assert.Equal(JTokenType.Null, rows[2]["IconID"].Type);

            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("https://node.jx3box.com/resource/std/skill", request.Uri.AbsoluteUri);
            Assert.Equal(
                "{\"ids\":[\"47037_0\"],\"fields\":[\"SkillID\",\"Level\",\"IconID\",\"Name\"]}",
                request.Body);
        }

        [Fact]
        public async Task Q4_buff_matches_id_and_level()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"BuffID\":7659,\"Level\":1,\"Name\":\"命陨\",\"IconID\":4557}")));
            var client = TestClient.Create(handler);

            var buff = await client.Resource.GetBuffAsync(7659, 1);

            Assert.Equal(7659, buff.BuffId);
            Assert.Equal(1, buff.Level);
            Assert.Equal("命陨", buff.Name);
            Assert.Equal(4557, buff.IconId);
            Assert.Equal(
                "https://node.jx3box.com/resource/std/buff.7659_1",
                Assert.Single(handler.Requests).Uri.AbsoluteUri);
        }

        [Fact]
        public async Task Q4_buff_wrong_level_or_id_is_rejected()
        {
            var wrongLevel = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"BuffID\":7659,\"Level\":2,\"Name\":\"命陨\",\"IconID\":4557}")));
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                TestClient.Create(wrongLevel).Resource.GetBuffAsync(7659, 1));

            var missingLevel = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"BuffID\":7659,\"Name\":\"命陨\",\"IconID\":4557}")));
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                TestClient.Create(missingLevel).Resource.GetBuffAsync(7659, 1));

            var wrongId = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"BuffID\":7658,\"Level\":1,\"Name\":\"命陨\",\"IconID\":4557}")));
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() =>
                TestClient.Create(wrongId).Resource.GetBuffAsync(7659, 1));

            var empty = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(empty).Resource.GetBuffAsync(7659, 1));
        }

        [Fact]
        public async Task Q4_buff_zero_or_null_icon_is_preserved_without_icon()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"BuffID\":7659,\"Level\":1,\"Name\":\"命陨\",\"IconID\":0}")));
            var buff = await TestClient.Create(handler).Resource.GetBuffAsync(7659, 1);

            Assert.Equal(7659, buff.BuffId);
            Assert.Null(buff.IconId);
        }
    }
}
