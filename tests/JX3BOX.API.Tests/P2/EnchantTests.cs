using System;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P2
{
    public sealed class EnchantTests
    {
        private const string EnchantArrayJson =
            "[{\"ID\":16675,\"Name\":\"定尘血石·伤·腰\",\"UIID\":\"腰带限时大附魔\",\"subtype\":2,\"icon\":null}," +
            "{\"ID\":16252,\"Name\":\"风语·头·铸（加速）\",\"UIID\":\"帽子\",\"subtype\":1,\"icon\":4362}]";

        private const string Stone843Json =
            "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":843,\"Name\":\"彩·见切·锐刃·痛击(陆)\",\"UIID\":\"30414\",\"stone_level\":6,\"icon\":2341}]}";

        private const string Stone430Json =
            "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":430,\"Name\":\"彩·霸体·锐刃·狂攻(壹)\",\"UIID\":\"30001\",\"stone_level\":1,\"icon\":2324}]}";

        private const string EmptyPageJson =
            "{\"total\":0,\"per\":10,\"pages\":0,\"page\":1,\"list\":[]}";

        [Fact]
        public async Task Q7_enchant_get_by_id_from_array()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EnchantArrayJson)));
            var client = TestClient.Create(handler);

            var big = await client.Enchant.GetAsync(16675);
            Assert.Equal(16675, big.Id);
            Assert.Equal("定尘血石·伤·腰", big.Name);
            Assert.Equal("腰带限时大附魔", big.Uiid);
            Assert.Equal(2, big.Subtype);
            Assert.Null(big.IconId);
            Assert.Equal(
                "https://node.jx3box.com/enchant/primary?client=std&id=16675",
                handler.Requests[0].Uri.AbsoluteUri);

            var small = await client.Enchant.GetAsync(16252);
            Assert.Equal(16252, small.Id);
            Assert.Equal("风语·头·铸（加速）", small.Name);
            Assert.Equal("帽子", small.Uiid);
            Assert.Equal(1, small.Subtype);
            Assert.Equal(4362, small.IconId);
        }

        [Fact]
        public async Task Q7_enchant_get_not_found_when_array_empty_or_target_absent()
        {
            var empty = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(empty).Enchant.GetAsync(16252));
            Assert.Equal(200, ex.HttpStatusCode);

            var other = new StubHandler((req, token) => Task.FromResult(Replies.Json(EnchantArrayJson)));
            await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(other).Enchant.GetAsync(99999));
        }

        [Fact]
        public async Task Q7_enchant_search_returns_array_and_empty_list()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EnchantArrayJson)));
            var client = TestClient.Create(handler);

            var items = await client.Enchant.SearchAsync(new EnchantQuery
            {
                Position = EquipPosition.Hat,
                Search = "加速",
                Subtype = 1
            });

            Assert.Equal(2, items.Count);
            Assert.Equal(16675, items[0].Id);
            Assert.Equal(16252, items[1].Id);
            var request = Assert.Single(handler.Requests);
            Assert.Equal("/enchant/primary", request.Uri.AbsolutePath);
            var query = request.Uri.Query;
            Assert.Contains("client=std", query);
            Assert.Contains("position=3", query);
            Assert.Contains("search=%E5%8A%A0%E9%80%9F", query);
            Assert.Contains("subtype=1", query);
            Assert.DoesNotContain("id=", query);

            var emptyHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var emptyItems = await TestClient.Create(emptyHandler).Enchant.SearchAsync(new EnchantQuery());
            Assert.Empty(emptyItems);
        }

        [Fact]
        public async Task Q7_stone_get_keeps_fields_and_primary_key_check()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(Stone843Json)));
            var client = TestClient.Create(handler);

            var stone = await client.Enchant.GetStoneAsync(843);

            Assert.Equal(843, stone.Id);
            Assert.Equal("彩·见切·锐刃·痛击(陆)", stone.Name);
            Assert.Equal("30414", stone.Uiid);
            Assert.Equal(6, stone.StoneLevel);
            Assert.Equal(2341, stone.IconId);
            Assert.Equal(
                "https://node.jx3box.com/enchant/stone?client=std&id=843",
                Assert.Single(handler.Requests).Uri.AbsoluteUri);

            var empty = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(empty).Enchant.GetStoneAsync(843));

            var other = new StubHandler((req, token) => Task.FromResult(Replies.Json(Stone430Json)));
            await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(other).Enchant.GetStoneAsync(843));
        }

        [Fact]
        public async Task Q8_stone_search_430_preserves_attribute_order()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(Stone430Json)));
            var client = TestClient.Create(handler);

            var page = await client.Enchant.SearchStonesAsync(new StoneQuery
            {
                T1 = "atVitalityBase",
                T2 = "atPhysicsAttackPowerBase",
                T3 = "atMeleeWeaponDamageBase",
                Level = 1
            });

            var request = Assert.Single(handler.Requests);
            Assert.Equal("/enchant/stone", request.Uri.AbsolutePath);
            Assert.Equal(
                "?client=std&t1=atVitalityBase&t2=atPhysicsAttackPowerBase&t3=atMeleeWeaponDamageBase&level=1",
                request.Uri.Query);

            Assert.Equal(1, page.Total);
            Assert.Equal(10, page.Per);
            Assert.Equal(1, page.Pages);
            Assert.Equal(1, page.PageNumber);
            var stone = Assert.Single(page.Items);
            Assert.Equal(430, stone.Id);
            Assert.Equal("彩·霸体·锐刃·狂攻(壹)", stone.Name);
            Assert.Equal("30001", stone.Uiid);
            Assert.Equal(1, stone.StoneLevel);
            Assert.Equal(2324, stone.IconId);
        }

        [Fact]
        public async Task Q8_stone_search_with_paging_and_empty_page()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            var client = TestClient.Create(handler);

            var page = await client.Enchant.SearchStonesAsync(new StoneQuery
            {
                Search = "锐刃",
                Attr = "atPhysicsAttackPowerBase",
                Page = 2,
                Per = 20
            });

            var request = Assert.Single(handler.Requests);
            Assert.Equal("/enchant/stone", request.Uri.AbsolutePath);
            var pairs = QueryHelper.Parse(request.Uri);
            Assert.Equal(5, pairs.Count);
            var parsed = QueryHelper.ToDictionary(request.Uri);
            Assert.Equal("std", parsed["client"]);
            Assert.Equal("锐刃", parsed["search"]);
            Assert.Equal("atPhysicsAttackPowerBase", parsed["attr"]);
            Assert.Equal("2", parsed["page"]);
            Assert.Equal("20", parsed["per"]);

            Assert.Equal(0, page.Total);
            Assert.Equal(10, page.Per);
            Assert.Equal(0, page.Pages);
            Assert.Equal(1, page.PageNumber);
            Assert.Empty(page.Items);
        }

        [Fact]
        public async Task Q7_stone_numeric_uiid_is_preserved_as_string()
        {
            const string json =
                "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":430,\"Name\":\"石\",\"UIID\":30001,\"stone_level\":1,\"icon\":0}]}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(json)));
            var page = await TestClient.Create(handler).Enchant.SearchStonesAsync(new StoneQuery());

            var stone = Assert.Single(page.Items);
            Assert.Equal("30001", stone.Uiid);
            Assert.Null(stone.IconId);
        }
    }
}
