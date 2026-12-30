using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace JX3BOX.API.Tests.P1
{
    public sealed class PzTests
    {
        private sealed class PlanResult
        {
            public PzPlan Plan { get; set; }

            public StubHandler Handler { get; set; }
        }

        private static async Task<PlanResult> LoadPlanAsync(Action<JObject> mutate = null)
        {
            var root = Fixtures.ApiObject;
            if (mutate != null)
            {
                mutate(root);
            }

            var json = root.ToString(Formatting.None);
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(json)));
            var client = TestClient.Create(handler);
            var plan = await client.Pz.GetAsync(1779563);
            return new PlanResult { Plan = plan, Handler = handler };
        }

        private static JObject P(JObject root)
        {
            return (JObject)root["data"];
        }

        private static int? ParseOptionalId(JToken token)
        {
            if (token == null || token.Type == JTokenType.Null)
            {
                return null;
            }

            if (token.Type == JTokenType.String && string.IsNullOrWhiteSpace((string)token))
            {
                return null;
            }

            return token.Value<int>();
        }

        [Fact]
        public async Task PZ1_plan_core_fields_and_request()
        {
            var result = await LoadPlanAsync();
            var plan = result.Plan;

            Assert.Equal(1779563, plan.Id);
            Assert.Equal("std", plan.Client);
            Assert.Equal(50, plan.GlobalLevel);
            Assert.Equal(10224, plan.Mount);
            Assert.Equal("箭心犹在_临时", plan.Title);
            Assert.Equal(17628, plan.Score);
            Assert.Equal(0, plan.Status);
            Assert.Equal(new DateTimeOffset(2026, 12, 30, 13, 45, 59, TimeSpan.Zero), plan.UpdatedAt);
            Assert.Equal(589116, plan.TalentId);
            Assert.NotNull(plan.TalentCode);
            Assert.Equal("4,3,2,1,2,3,2,9,11", plan.TalentCode.Sq);
            Assert.Equal("惊羽诀", plan.TalentCode.Xf);
            Assert.Equal("std", plan.TalentCode.Client);
            Assert.Equal("v20261030", plan.TalentCode.Version);

            var request = Assert.Single(result.Handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://cms.jx3box.com/api/cms/app/pz/1779563", request.Uri.AbsoluteUri);
        }

        [Fact]
        public async Task PZ2_equipment_list_matches_web_export_and_snapshot()
        {
            var plan = (await LoadPlanAsync()).Plan;
            var web = Fixtures.WebObject;
            var expectedEquip = (JObject)web["EquipList"];

            Assert.Equal(expectedEquip.Count, plan.EquipList.Count);
            Assert.Equal(
                new HashSet<string>(expectedEquip.Properties().Select(p => p.Name)),
                new HashSet<string>(plan.EquipList.Keys));

            var sockets = 0;
            foreach (var property in expectedEquip.Properties())
            {
                var expected = (JObject)property.Value;
                var actual = plan.EquipList[property.Name];

                Assert.Equal((string)expected["id"], actual.Eid);
                Assert.Equal(expected["strength"].Value<int>(), actual.Strength);
                var expectedEmbedding = expected["embedding"].Select(t => t.Value<int>()).ToArray();
                Assert.Equal(expectedEmbedding, actual.Embedding.ToArray());
                sockets += expectedEmbedding.Length;

                Assert.Equal(ParseOptionalId(expected["stone"]), actual.StoneId);
                Assert.Equal(ParseOptionalId(expected["enchant"]), actual.EnchantId);
                Assert.Equal(ParseOptionalId(expected["enhance"]), actual.EnhanceId);
            }

            Assert.Equal(18, sockets);

            var snapshot = (JObject)P(Fixtures.ApiObject)["snapshot"];
            foreach (var property in snapshot.Properties())
            {
                if (!plan.EquipList.ContainsKey(property.Name))
                {
                    continue;
                }

                var expectedSnapshot = (JObject)property.Value["equip"];
                var actual = plan.EquipList[property.Name];
                Assert.Equal(expectedSnapshot["ID"].Value<int>(), actual.EquipId);
                Assert.Equal((string)expectedSnapshot["Name"], actual.Name);
                Assert.Equal(expectedSnapshot["Level"].Value<int>(), actual.Level);
                Assert.Equal(expectedSnapshot["_IconID"].Value<int>(), actual.IconId);
            }

            var weapon = plan.EquipList[PzSlots.PrimaryWeapon];
            Assert.Equal("6_46492", weapon.Eid);
            Assert.Equal(843, weapon.StoneId);
            Assert.Equal(6839, weapon.IconId);
            Assert.Equal(16252, plan.EquipList[PzSlots.Hat].EnhanceId);
            Assert.Equal(16675, plan.EquipList[PzSlots.Belt].EnchantId);
            Assert.Equal(16678, plan.EquipList[PzSlots.Jacket].EnchantId);
            Assert.Empty(plan.EquipList[PzSlots.Ring1].Embedding);
        }

        [Fact]
        public async Task PZ3_talents_and_all_panel_attributes_match_web_export()
        {
            var plan = (await LoadPlanAsync()).Plan;
            var web = Fixtures.WebObject;
            var apiTalents = (JArray)P(Fixtures.ApiObject)["talent_pzcode"];
            var expectedTalents = (JArray)web["TalentCode"];

            Assert.Equal(9, plan.Talents.Count);
            Assert.Equal(expectedTalents.Count, plan.Talents.Count);
            for (var i = 0; i < expectedTalents.Count; i++)
            {
                var expected = (JObject)expectedTalents[i];
                var actual = plan.Talents[i];
                Assert.Equal(expected["id"].Value<int>(), actual.Id);
                Assert.Equal((string)expected["name"], actual.Name);
                Assert.Equal(apiTalents[i]["icon"].Value<int>(), actual.IconId);
            }

            var expectedPanel = new JObject();
            foreach (var property in web.Properties())
            {
                if (property.Name == "EquipList" ||
                    property.Name == "Title" ||
                    property.Name == "TalentCode" ||
                    property.Name == "Mount" ||
                    property.Name == "Score")
                {
                    continue;
                }

                expectedPanel[property.Name] = property.Value;
            }

            Assert.Equal(27, expectedPanel.Count);
            Assert.NotNull(plan.Attributes);

            foreach (var property in expectedPanel.Properties())
            {
                var clr = typeof(PzAttributes).GetProperty(property.Name);
                Assert.NotNull(clr);
                var actual = clr.GetValue(plan.Attributes);
                Assert.NotNull(actual);

                if (property.Name.EndsWith("Rate", StringComparison.Ordinal) ||
                    property.Name.EndsWith("Percent", StringComparison.Ordinal))
                {
                    var difference = Math.Abs((double)actual - property.Value.Value<double>());
                    Assert.True(difference <= 1e-12, property.Name + " 差异 " + difference);
                }
                else
                {
                    Assert.Equal(property.Value.Value<int>(), (int)actual);
                }
            }

            Assert.Equal(0.0029296875, plan.Attributes.HastePercent.Value, 12);
            Assert.Equal(39, plan.Attributes.Haste);
            Assert.Equal(1.809350567825144, plan.Attributes.PhysicsCriticalDamagePowerPercent.Value, 12);
        }

        [Fact]
        public async Task PZ4_numeric_strings_nulls_and_unknown_fields_are_tolerated()
        {
            var current = await LoadPlanAsync(root =>
            {
                var data = P(root);
                data["mount"] = "10224";
                ((JObject)data["content"][PzSlots.Hat])["enhance"] = "16252";
                ((JObject)data["content"][PzSlots.Belt])["enchant"] = JValue.CreateNull();
                ((JObject)data["data"])["CustomStat"] = 123;
                data["foo"] = "bar";
            });

            var plan = current.Plan;
            Assert.Equal(10224, plan.Mount);
            Assert.Equal(16252, plan.EquipList[PzSlots.Hat].EnhanceId);
            Assert.Null(plan.EquipList[PzSlots.Belt].EnchantId);
            Assert.Equal(0, plan.Attributes.SurplusValue);
            Assert.Equal(123, plan.Attributes.Raw["CustomStat"].Value<int>());
            Assert.Equal("bar", plan.Raw["foo"].Value<string>());

            var removed = await LoadPlanAsync(root => ((JObject)P(root)["data"]).Remove("SurplusValue"));
            Assert.Null(removed.Plan.Attributes.SurplusValue);
        }

        [Fact]
        public async Task PZ5_missing_panel_keeps_equipment_and_talents()
        {
            var plan = (await LoadPlanAsync(root => P(root).Remove("data"))).Plan;

            Assert.Null(plan.Attributes);
            Assert.Equal(12, plan.EquipList.Count);
            Assert.Equal(9, plan.Talents.Count);
        }

        [Fact]
        public async Task PZ5_missing_talents_returns_empty_collection()
        {
            var plan = (await LoadPlanAsync(root => P(root).Remove("talent_pzcode"))).Plan;

            Assert.NotNull(plan.Attributes);
            Assert.Empty(plan.Talents);
            Assert.Equal(12, plan.EquipList.Count);
        }

        [Fact]
        public async Task PZ5_missing_snapshot_keeps_equipment_configuration()
        {
            var plan = (await LoadPlanAsync(root => P(root).Remove("snapshot"))).Plan;

            Assert.Equal(12, plan.EquipList.Count);
            Assert.All(plan.EquipList.Values, equipment =>
            {
                Assert.NotNull(equipment.Eid);
                Assert.Null(equipment.Name);
                Assert.Null(equipment.Level);
                Assert.Null(equipment.IconId);
            });

            var weapon = plan.EquipList[PzSlots.PrimaryWeapon];
            Assert.Equal("6_46492", weapon.Eid);
            Assert.Equal(6, weapon.Strength);
            Assert.Equal(new[] { 7, 7, 7 }, weapon.Embedding.ToArray());
            Assert.Equal(843, weapon.StoneId);
        }

        [Fact]
        public async Task PZ5_all_slots_empty_returns_empty_equip_list()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                var content = (JObject)P(root)["content"];
                foreach (var slot in content.Properties().Select(p => p.Name).ToList())
                {
                    var slotObj = (JObject)content[slot];
                    slotObj["equip"] = "";
                    slotObj["embedding"] = new JArray();
                }
            })).Plan;

            Assert.Empty(plan.EquipList);
            Assert.NotNull(plan.Attributes);
            Assert.Equal(9, plan.Talents.Count);
        }

        [Fact]
        public async Task PZ6_sample_skips_empty_tertiary_weapon()
        {
            var plan = (await LoadPlanAsync()).Plan;

            Assert.False(plan.EquipList.ContainsKey(PzSlots.TertiaryWeapon));
            Assert.Equal(12, plan.EquipList.Count);
        }

        [Fact]
        public async Task PZ6_equipped_tertiary_weapon_uses_weapon_prefix()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                var tertiary = (JObject)P(root)["content"][PzSlots.TertiaryWeapon];
                tertiary["equip"] = 46286;
                tertiary["strength"] = 6;
                tertiary["embedding"] = new JArray(7);
            })).Plan;

            var actual = plan.EquipList[PzSlots.TertiaryWeapon];
            Assert.Equal("6_46286", actual.Eid);
            Assert.Equal(6, actual.Strength);
            Assert.Equal("6_46492", plan.EquipList[PzSlots.PrimaryWeapon].Eid);
        }

        [Fact]
        public async Task PZ6_food_slot_is_skipped()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                ((JObject)P(root)["content"])["FOOD"] = new JObject
                {
                    ["equip"] = 999999,
                    ["strength"] = 1,
                    ["embedding"] = new JArray(1)
                };
            })).Plan;

            Assert.Equal(12, plan.EquipList.Count);
            Assert.False(plan.EquipList.ContainsKey("FOOD"));
            Assert.False(plan.UnknownSlots.ContainsKey("FOOD"));
        }

        [Fact]
        public async Task PZ6_unknown_nonempty_slot_is_preserved_with_diagnostic()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                ((JObject)P(root)["content"])["CUSTOM_SLOT"] = new JObject
                {
                    ["equip"] = 12345,
                    ["strength"] = 2,
                    ["embedding"] = new JArray(5, 6)
                };
            })).Plan;

            Assert.Equal(12, plan.EquipList.Count);
            Assert.False(plan.EquipList.ContainsKey("CUSTOM_SLOT"));
            Assert.True(plan.UnknownSlots.ContainsKey("CUSTOM_SLOT"));
            Assert.Equal(12345, plan.UnknownSlots["CUSTOM_SLOT"]["equip"].Value<int>());
            Assert.Contains(plan.Diagnostics, d => d.Contains("CUSTOM_SLOT"));
        }

        [Fact]
        public async Task PZ6_snapshot_id_conflict_is_reported_and_not_attached()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                var snapshotEquip = (JObject)P(root)["snapshot"][PzSlots.Hat]["equip"];
                snapshotEquip["ID"] = 999999;
                snapshotEquip["Name"] = "错误的帽子";
                snapshotEquip["_IconID"] = 123;
            })).Plan;

            var hat = plan.EquipList[PzSlots.Hat];
            Assert.Equal("7_111928", hat.Eid);
            Assert.Equal(111928, hat.EquipId);
            Assert.Equal(6, hat.Strength);
            Assert.Null(hat.Name);
            Assert.Null(hat.Level);
            Assert.Null(hat.IconId);
            Assert.Contains(plan.Diagnostics, d => d.Contains(PzSlots.Hat) && d.Contains("999999"));
            Assert.Equal("寻踪觅宝·隐声弩", plan.EquipList[PzSlots.PrimaryWeapon].Name);
        }

        [Fact]
        public async Task PZ7_embeddings_order_rings_and_other_mount_level_are_preserved()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                var data = P(root);
                data["mount"] = 10081;
                data["global_level"] = 110;

                var content = (JObject)data["content"];
                ((JObject)content[PzSlots.Hat])["embedding"] = new JArray(5, 8, 6);
                ((JObject)content[PzSlots.Ring1])["embedding"] = new JArray(8, 8);
                ((JObject)content[PzSlots.Ring2])["embedding"] = new JArray(4);

                var reordered = new JObject();
                foreach (var property in content.Properties().Reverse())
                {
                    reordered[property.Name] = property.Value;
                }

                data["content"] = reordered;
            })).Plan;

            Assert.Equal(10081, plan.Mount);
            Assert.Equal(110, plan.GlobalLevel);
            Assert.Equal(12, plan.EquipList.Count);
            Assert.Equal(new[] { 5, 8, 6 }, plan.EquipList[PzSlots.Hat].Embedding.ToArray());
            Assert.Equal(new[] { 8, 8 }, plan.EquipList[PzSlots.Ring1].Embedding.ToArray());
            Assert.Equal(new[] { 4 }, plan.EquipList[PzSlots.Ring2].Embedding.ToArray());
            Assert.Equal("8_51642", plan.EquipList[PzSlots.Ring1].Eid);
            Assert.Equal("8_49726", plan.EquipList[PzSlots.Ring2].Eid);
            Assert.DoesNotContain(plan.Diagnostics, d => d.Contains("RING"));
        }

        [Fact]
        public async Task PZ8_cms_50006_is_not_found_with_http_200_and_business_code()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"code\":50006,\"msg\":\"方案不存在\",\"data\":null}")));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() => client.Pz.GetAsync(99999999));
            Assert.Equal(200, ex.HttpStatusCode);
            Assert.Equal(50006, ex.BusinessCode);
        }

        [Fact]
        public async Task PZ8_missing_plan_id_is_response_error()
        {
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => LoadPlanAsync(root => P(root).Remove("id")));
        }

        [Fact]
        public async Task PZ8_mismatched_plan_id_is_response_error()
        {
            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => LoadPlanAsync(root => P(root)["id"] = 123456));
        }

        [Fact]
        public void PZ9_slot_constants_and_position_enum_match_table()
        {
            Assert.Equal("PRIMARY_WEAPON", PzSlots.PrimaryWeapon);
            Assert.Equal("SECONDARY_WEAPON", PzSlots.SecondaryWeapon);
            Assert.Equal("TERTIARY_WEAPON", PzSlots.TertiaryWeapon);
            Assert.Equal("HAT", PzSlots.Hat);
            Assert.Equal("JACKET", PzSlots.Jacket);
            Assert.Equal("BELT", PzSlots.Belt);
            Assert.Equal("WRIST", PzSlots.Wrist);
            Assert.Equal("BOTTOMS", PzSlots.Bottoms);
            Assert.Equal("SHOES", PzSlots.Shoes);
            Assert.Equal("NECKLACE", PzSlots.Necklace);
            Assert.Equal("PENDANT", PzSlots.Pendant);
            Assert.Equal("RING_1", PzSlots.Ring1);
            Assert.Equal("RING_2", PzSlots.Ring2);

            var slotValues = new[]
            {
                PzSlots.PrimaryWeapon, PzSlots.SecondaryWeapon, PzSlots.TertiaryWeapon,
                PzSlots.Hat, PzSlots.Jacket, PzSlots.Belt, PzSlots.Wrist, PzSlots.Bottoms, PzSlots.Shoes,
                PzSlots.Necklace, PzSlots.Pendant, PzSlots.Ring1, PzSlots.Ring2
            };
            Assert.Equal(13, slotValues.Distinct(StringComparer.Ordinal).Count());

            Assert.Equal(0, (int)EquipPosition.PrimaryWeapon);
            Assert.Equal(1, (int)EquipPosition.SecondaryWeapon);
            Assert.Equal(0, (int)EquipPosition.TertiaryWeapon);
            Assert.Equal(3, (int)EquipPosition.Hat);
            Assert.Equal(2, (int)EquipPosition.Jacket);
            Assert.Equal(6, (int)EquipPosition.Belt);
            Assert.Equal(10, (int)EquipPosition.Wrist);
            Assert.Equal(8, (int)EquipPosition.Bottoms);
            Assert.Equal(9, (int)EquipPosition.Shoes);
            Assert.Equal(4, (int)EquipPosition.Necklace);
            Assert.Equal(7, (int)EquipPosition.Pendant);
            Assert.Equal(5, (int)EquipPosition.Ring1);
            Assert.Equal(5, (int)EquipPosition.Ring2);

            var enumValues = (EquipPosition[])Enum.GetValues(typeof(EquipPosition));
            Assert.Equal(13, enumValues.Length);
            Assert.Equal(11, enumValues.Select(v => (int)v).Distinct().Count());
        }

        [Fact]
        public async Task PZ9_primary_tertiary_and_both_rings_read_by_constant()
        {
            var plan = (await LoadPlanAsync(root =>
            {
                var data = P(root);
                var content = (JObject)data["content"];
                var snapshot = (JObject)data["snapshot"];
                SetSlot(content, snapshot, PzSlots.PrimaryWeapon, 40001, "主武器", 7001);
                SetSlot(content, snapshot, PzSlots.TertiaryWeapon, 40002, "第三武器", 7002);
                SetSlot(content, snapshot, PzSlots.Ring1, 50001, "戒指一", 7003);
                SetSlot(content, snapshot, PzSlots.Ring2, 50002, "戒指二", 7004);
            })).Plan;

            var primary = plan.EquipList[PzSlots.PrimaryWeapon];
            var tertiary = plan.EquipList[PzSlots.TertiaryWeapon];
            var ring1 = plan.EquipList[PzSlots.Ring1];
            var ring2 = plan.EquipList[PzSlots.Ring2];

            Assert.Equal("6_40001", primary.Eid);
            Assert.Equal("主武器", primary.Name);
            Assert.Equal(7001, primary.IconId);
            Assert.Equal("6_40002", tertiary.Eid);
            Assert.Equal("第三武器", tertiary.Name);
            Assert.Equal(7002, tertiary.IconId);
            Assert.Equal("8_50001", ring1.Eid);
            Assert.Equal("戒指一", ring1.Name);
            Assert.Equal(7003, ring1.IconId);
            Assert.Equal("8_50002", ring2.Eid);
            Assert.Equal("戒指二", ring2.Name);
            Assert.Equal(7004, ring2.IconId);
        }

        private static void SetSlot(
            JObject content,
            JObject snapshot,
            string slot,
            int equipId,
            string name,
            int iconId)
        {
            var slotObj = (JObject)content[slot];
            slotObj["equip"] = equipId;
            slotObj["strength"] = 6;
            slotObj["embedding"] = new JArray(7, 7);
            slotObj["stone"] = "";
            slotObj["enchant"] = "";
            slotObj["enhance"] = "";
            snapshot[slot] = new JObject
            {
                ["equip"] = new JObject
                {
                    ["ID"] = equipId,
                    ["Name"] = name,
                    ["Level"] = 965,
                    ["_IconID"] = iconId
                }
            };
        }
    }
}
