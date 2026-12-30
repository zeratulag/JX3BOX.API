using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.Live
{
    /// <summary>仅在 JX3BOX_LIVE_TESTS=1 时运行的在线连通性与结构测试。</summary>
    public sealed class LiveTests
    {
        private static readonly Jx3BoxClient Client = new Jx3BoxClient();

        [LiveFact]
        public async Task Live_icon_2345_returns_decodable_png_signature()
        {
            var bytes = await Client.Icon.GetAsync(2345);
            Assert.True(bytes.Length > 8);
            Assert.Equal((byte)0x89, bytes[0]);
            Assert.Equal((byte)'P', bytes[1]);
            Assert.Equal((byte)'N', bytes[2]);
            Assert.Equal((byte)'G', bytes[3]);
        }

        [LiveFact]
        public async Task Live_plan_1779563_is_readable()
        {
            var plan = await Client.Pz.GetAsync(1779563);
            Assert.Equal(1779563, plan.Id);
            Assert.Equal("std", plan.Client);
            Assert.NotNull(plan.UpdatedAt);
            Assert.NotEmpty(plan.EquipList);
            Assert.True(plan.EquipList.ContainsKey(PzSlots.PrimaryWeapon));
        }

        [LiveFact]
        public async Task Live_plan_search_first_page()
        {
            var page = await Client.Pz.SearchAsync(new PzQuery { Mount = 10224, Per = 5, Page = 1 });
            Assert.Equal(5, page.Per);
            Assert.Equal(1, page.PageNumber);
            Assert.NotEmpty(page.Items);
            Assert.All(page.Items, item => Assert.True(item.Id > 0));
        }

        [LiveFact]
        public async Task Live_resource_samples()
        {
            var item = await Client.Resource.GetItemAsync(555);
            Assert.Equal(555, item.ItemId);
            Assert.Equal(251, item.IconId);

            var skill = await Client.Resource.GetSkillAsync(47037, 0);
            Assert.Equal(47037, skill.SkillId);
            Assert.Equal(1, skill.Level);
            Assert.Equal(28351, skill.IconId);

            var buff = await Client.Resource.GetBuffAsync(7659, 1);
            Assert.Equal(7659, buff.BuffId);
            Assert.Equal(1, buff.Level);
            Assert.NotNull(buff.IconId);

            var merged = await Client.Resource.GetItemsMergedAsync(new[] { "6_44280", "7_111502", "8_51662" });
            Assert.Equal(3, merged.Count);
            Assert.Contains(merged, i => i.Id == "6_44280");
            Assert.Contains(merged, i => i.Id == "7_111502");
            Assert.Contains(merged, i => i.Id == "8_51662");
        }

        [LiveFact]
        public async Task Live_equip_samples_and_range_search()
        {
            var weapon = await Client.Equip.GetAsync("6_46492");
            Assert.Equal(46492, weapon.Id);
            Assert.Equal("6_46492", weapon.Eid);
            Assert.Equal(6839, weapon.IconId);

            var armor = await Client.Equip.GetAsync("7_111928");
            Assert.Equal(111928, armor.Id);
            Assert.Equal(7986, armor.IconId);

            var trinket = await Client.Equip.GetAsync("8_51642");
            Assert.Equal(51642, trinket.Id);
            Assert.Equal(27012, trinket.IconId);

            var range = await Client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Position = EquipPosition.Hat,
                Duty = 2,
                PvType = 1,
                MinLevel = 900,
                MaxLevel = 1095,
                Per = 3
            });
            Assert.Equal(3, range.Per);
            Assert.NotEmpty(range.Items);
            Assert.All(range.Items, e => Assert.True(e.Level >= 900 && e.Level <= 1095));
        }

        [LiveFact]
        public async Task Live_enchant_and_stone_samples()
        {
            var big = await Client.Enchant.GetAsync(16675);
            Assert.Equal(16675, big.Id);
            Assert.False(string.IsNullOrEmpty(big.Uiid));

            var small = await Client.Enchant.GetAsync(16252);
            Assert.Equal(16252, small.Id);
            Assert.Equal(4362, small.IconId);

            var stone = await Client.Enchant.GetStoneAsync(843);
            Assert.Equal(843, stone.Id);
            Assert.Equal(6, stone.StoneLevel);
            Assert.Equal(2341, stone.IconId);

            var hatEnchants = await Client.Enchant.SearchAsync(new EnchantQuery
            {
                Position = EquipPosition.Hat,
                Subtype = 1,
                Search = "加速"
            });
            Assert.NotEmpty(hatEnchants);
            Assert.All(hatEnchants, e => Assert.True(e.Id > 0));

            var orderedStones = await Client.Enchant.SearchStonesAsync(new StoneQuery
            {
                T1 = "atVitalityBase",
                T2 = "atPhysicsAttackPowerBase",
                T3 = "atMeleeWeaponDamageBase",
                Level = 1
            });
            Assert.Contains(orderedStones.Items, s => s.Id == 430);
        }
    }
}
