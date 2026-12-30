using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P2
{
    public sealed class EquipTests
    {
        private const string EmptyPageJson =
            "{\"total\":0,\"per\":10,\"pages\":0,\"page\":1,\"list\":[]}";

        [Theory]
        [InlineData("6_46492", "weapon", 46492, "寻踪觅宝·隐声弩", 239928, 6839)]
        [InlineData("7_111928", "armor", 111928, "寻踪觅宝·峙野帽", 239905, 7986)]
        [InlineData("8_51642", "trinket", 51642, "倒悬渊·太浮", 246000, 27012)]
        public async Task Q5_equip_get_uses_prefix_table_and_underscore_icon(
            string eid, string segment, int id, string name, int uiid, int iconId)
        {
            var json = "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":" + id +
                       ",\"Name\":\"" + name + "\",\"Level\":965,\"UiID\":" + uiid +
                       ",\"IconID\":null,\"_IconID\":" + iconId + "}]}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(json)));
            var client = TestClient.Create(handler);

            var equipment = await client.Equip.GetAsync(eid);

            Assert.Equal(id, equipment.Id);
            Assert.Equal(eid, equipment.Eid);
            Assert.Equal(name, equipment.Name);
            Assert.Equal(965, equipment.Level);
            Assert.Equal(uiid, equipment.UiId);
            Assert.Equal(iconId, equipment.IconId);
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal(
                "https://node.jx3box.com/equip/" + segment + "?client=std&id=" + id,
                request.Uri.AbsoluteUri);
        }

        [Fact]
        public async Task Q5_get_skips_other_ids_and_reports_not_found_when_absent()
        {
            const string pageWithTarget =
                "{\"total\":2,\"per\":10,\"pages\":1,\"page\":1,\"list\":[" +
                "{\"ID\":111927,\"Name\":\"其他装备\",\"Level\":965,\"_IconID\":1}," +
                "{\"ID\":111928,\"Name\":\"寻踪觅宝·峙野帽\",\"Level\":965,\"_IconID\":7986}]}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(pageWithTarget)));
            var equipment = await TestClient.Create(handler).Equip.GetAsync("7_111928");
            Assert.Equal(111928, equipment.Id);
            Assert.Equal("寻踪觅宝·峙野帽", equipment.Name);
            Assert.Equal(7986, equipment.IconId);

            const string pageWithoutTarget =
                "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":111927,\"Name\":\"其他装备\",\"Level\":965,\"_IconID\":1}]}";
            var mismatch = new StubHandler((req, token) => Task.FromResult(Replies.Json(pageWithoutTarget)));
            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(mismatch).Equip.GetAsync("7_111928"));
            Assert.Equal(200, ex.HttpStatusCode);

            var empty = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() =>
                TestClient.Create(empty).Equip.GetAsync("7_111928"));
        }

        [Fact]
        public async Task Q5_icon_prefers_underscore_field_and_falls_back_to_normal_field()
        {
            const string conflict =
                "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":111928,\"Name\":\"帽\",\"Level\":965,\"IconID\":111,\"_IconID\":7986}]}";
            var conflictHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(conflict)));
            var equipment = await TestClient.Create(conflictHandler).Equip.GetAsync("7_111928");
            Assert.Equal(7986, equipment.IconId);

            const string fallback =
                "{\"total\":1,\"per\":10,\"pages\":1,\"page\":1,\"list\":[{\"ID\":111928,\"Name\":\"帽\",\"Level\":965,\"IconID\":222}]}";
            var fallbackHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(fallback)));
            var fallbackEquipment = await TestClient.Create(fallbackHandler).Equip.GetAsync("7_111928");
            Assert.Equal(222, fallbackEquipment.IconId);
        }

        [Fact]
        public async Task Q6_search_encodes_name_attributes_and_preserves_parameter_case()
        {
            const string pageJson =
                "{\"total\":2,\"per\":3,\"pages\":1,\"page\":2,\"list\":[{\"ID\":46492,\"Name\":\"对影阎罗·魉\",\"Level\":672,\"UiID\":239928,\"_IconID\":6839}]}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(pageJson)));
            var client = TestClient.Create(handler);

            var page = await client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Weapon,
                Position = EquipPosition.PrimaryWeapon,
                Name = "对影阎罗",
                Attr = new[] { "atPhysicsAttackPower", "atHaste" },
                _Attr = new[] { "atVitalityBase" },
                BelongSchool = "bx",
                MagicKind = "1",
                Pz = "1",
                Level = 672,
                Page = 2,
                Per = 3
            });

            var request = Assert.Single(handler.Requests);
            Assert.Equal("/equip/weapon", request.Uri.AbsolutePath);
            var rawQuery = request.Uri.Query;
            Assert.Contains("client=std", rawQuery);
            Assert.Contains("position=0", rawQuery);
            Assert.Contains("name=%E5%AF%B9%E5%BD%B1%E9%98%8E%E7%BD%97", rawQuery);
            Assert.Contains("level=672", rawQuery);
            Assert.Contains("attr=atPhysicsAttackPower%2CatHaste", rawQuery);
            Assert.Contains("_attr=atVitalityBase", rawQuery);
            Assert.Contains("BelongSchool=bx", rawQuery);
            Assert.Contains("MagicKind=1", rawQuery);
            Assert.Contains("pz=1", rawQuery);
            Assert.Contains("page=2", rawQuery);
            Assert.Contains("per=3", rawQuery);

            var parsed = QueryHelper.ToDictionary(request.Uri);
            Assert.Equal("对影阎罗", parsed["name"]);
            Assert.Equal("atPhysicsAttackPower,atHaste", parsed["attr"]);
            Assert.Equal("atVitalityBase", parsed["_attr"]);
            Assert.DoesNotContain("PrimaryWeapon", request.Uri.AbsoluteUri);
            Assert.False(parsed.ContainsKey("Position"));

            Assert.Equal(2, page.Total);
            Assert.Equal(2, page.PageNumber);
            var equipment = Assert.Single(page.Items);
            Assert.Equal("6_46492", equipment.Eid);
            Assert.Equal(6839, equipment.IconId);
        }

        [Fact]
        public async Task Q6_special_characters_in_name_are_encoded_once()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            var client = TestClient.Create(handler);

            await client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Weapon,
                Name = "A&B+C 对影"
            });

            var request = Assert.Single(handler.Requests);
            Assert.Contains("name=A%26B%2BC%20%E5%AF%B9%E5%BD%B1", request.Uri.Query);
            var pairs = QueryHelper.Parse(request.Uri);
            Assert.Equal(2, pairs.Count);
            Assert.Equal("A&B+C 对影", QueryHelper.ToDictionary(request.Uri)["name"]);
        }

        [Fact]
        public async Task Q6_level_filter_is_exact_or_a_two_sided_range()
        {
            var exactHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            await TestClient.Create(exactHandler).Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Level = 900
            });
            var exactQuery = exactHandler.Requests[0].Uri.Query;
            var exactParams = QueryHelper.ToDictionary(exactHandler.Requests[0].Uri);
            Assert.Equal("900", exactParams["level"]);
            Assert.False(exactParams.ContainsKey("min_level"));
            Assert.False(exactParams.ContainsKey("max_level"));

            var rangeHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            await TestClient.Create(rangeHandler).Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                MinLevel = 900,
                MaxLevel = 1095
            });
            var rangeQuery = rangeHandler.Requests[0].Uri.Query;
            Assert.Contains("min_level=900", rangeQuery);
            Assert.Contains("max_level=1095", rangeQuery);
            Assert.False(QueryHelper.ToDictionary(rangeHandler.Requests[0].Uri).ContainsKey("level"));
        }

        [Fact]
        public async Task Q5_search_maps_items_with_eid_from_subtype()
        {
            const string pageJson =
                "{\"total\":18,\"per\":3,\"pages\":6,\"page\":1,\"list\":[" +
                "{\"ID\":111928,\"Name\":\"寻踪觅宝·峙野帽\",\"Level\":900,\"UiID\":239905,\"_IconID\":7986}," +
                "{\"ID\":111929,\"Name\":\"另一顶帽\",\"Level\":965,\"UiID\":239906,\"_IconID\":7987}]}";
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(pageJson)));
            var client = TestClient.Create(handler);

            var page = await client.Equip.SearchAsync(new EquipQuery { Subtype = EquipSubtype.Armor, Per = 3 });

            Assert.Equal(18, page.Total);
            Assert.Equal(3, page.Per);
            Assert.Equal(6, page.Pages);
            Assert.Equal(1, page.PageNumber);
            Assert.Equal(2, page.Items.Count);
            Assert.Equal("7_111928", page.Items[0].Eid);
            Assert.Equal("7_111929", page.Items[1].Eid);
            Assert.Equal(7986, page.Items[0].IconId);
            Assert.Equal("/equip/armor", Assert.Single(handler.Requests).Uri.AbsolutePath);
        }

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(1)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(4)]
        [InlineData(5)]
        [InlineData(6)]
        [InlineData(7)]
        [InlineData(8)]
        [InlineData(9)]
        [InlineData(10)]
        public async Task Q6a_position_number_is_sent_for_equip_and_enchant_queries(int? positionValue)
        {
            var position = positionValue.HasValue ? (EquipPosition?)positionValue.Value : null;

            var equipHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
            var equipClient = TestClient.Create(equipHandler);
            await equipClient.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Position = position
            });
            var equipQuery = equipHandler.Requests[0].Uri.Query;
            if (positionValue.HasValue)
            {
                Assert.Contains("position=" + positionValue.Value, equipQuery);
            }
            else
            {
                Assert.DoesNotContain("position", equipQuery);
            }

            var enchantHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
            var enchantClient = TestClient.Create(enchantHandler);
            await enchantClient.Enchant.SearchAsync(new EnchantQuery { Position = position });
            var enchantQuery = enchantHandler.Requests[0].Uri.Query;
            if (positionValue.HasValue)
            {
                Assert.Contains("position=" + positionValue.Value, enchantQuery);
            }
            else
            {
                Assert.DoesNotContain("position", enchantQuery);
            }

            Assert.DoesNotContain("Weapon", equipQuery);
            Assert.DoesNotContain("Ring", equipQuery);
            Assert.DoesNotContain("Hat", enchantQuery);
        }

        [Fact]
        public async Task Q6a_alias_positions_send_shared_numbers()
        {
            var cases = new[]
            {
                new KeyValuePair<EquipPosition, int>(EquipPosition.PrimaryWeapon, 0),
                new KeyValuePair<EquipPosition, int>(EquipPosition.TertiaryWeapon, 0),
                new KeyValuePair<EquipPosition, int>(EquipPosition.SecondaryWeapon, 1),
                new KeyValuePair<EquipPosition, int>(EquipPosition.Ring1, 5),
                new KeyValuePair<EquipPosition, int>(EquipPosition.Ring2, 5)
            };

            foreach (var item in cases)
            {
                var equipHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json(EmptyPageJson)));
                await TestClient.Create(equipHandler).Equip.SearchAsync(new EquipQuery
                {
                    Subtype = EquipSubtype.Weapon,
                    Position = item.Key
                });
                Assert.Contains("position=" + item.Value, equipHandler.Requests[0].Uri.Query);

                var enchantHandler = new StubHandler((req, token) => Task.FromResult(Replies.Json("[]")));
                await TestClient.Create(enchantHandler).Enchant.SearchAsync(new EnchantQuery { Position = item.Key });
                Assert.Contains("position=" + item.Value, enchantHandler.Requests[0].Uri.Query);
            }
        }
    }
}
