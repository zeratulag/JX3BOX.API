using System;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P0
{
    public sealed class InputValidationTests
    {
        private static StubHandler ForbidRequests()
        {
            return new StubHandler((req, token) => throw new InvalidOperationException("不应发送请求"));
        }

        [Fact]
        public async Task Numeric_ids_and_levels_are_validated_before_sending()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Icon.GetAsync(0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Icon.GetAsync(-1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Pz.GetAsync(0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Pz.GetAsync(-5));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Resource.GetItemAsync(0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Resource.GetSkillAsync(0, 1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Resource.GetSkillAsync(1, -1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Resource.GetBuffAsync(0, 1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Resource.GetBuffAsync(1, -1));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Enchant.GetAsync(0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Enchant.GetStoneAsync(0));

            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Equip_eid_format_is_validated_before_sending()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);
            var invalid = new[]
            {
                "5_12002", "6_0", "6_abc", "a_1", "6_1_2", "6_", "6_ 1", "6_1 ", "06_1", "6_-1", "6_1/../x", ""
            };

            foreach (var eid in invalid)
            {
                await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Equip.GetAsync(eid));
            }

            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Equip.GetAsync(null));
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Merged_ids_are_validated_before_sending()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);
            var invalid = new[] { "4_1", "9_1", "6_0", "6_a", "6_1_2", "6_", "", "6_ 1", "-6_1", "6_1 " };

            foreach (var id in invalid)
            {
                var value = id;
                await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Resource.GetItemsMergedAsync(new[] { value }));
            }

            await Assert.ThrowsAnyAsync<ArgumentException>(() => client.Resource.GetItemsMergedAsync(new string[] { null }));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Resource.GetItemsMergedAsync(null));
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Null_query_objects_are_rejected()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Pz.SearchAsync(null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Equip.SearchAsync(null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Enchant.SearchAsync(null));
            await Assert.ThrowsAsync<ArgumentNullException>(() => client.Enchant.SearchStonesAsync(null));
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Equip_query_validation_rejects_invalid_combinations()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<ArgumentException>(() => client.Equip.SearchAsync(new EquipQuery()));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Level = 900,
                MinLevel = 900,
                MaxLevel = 1095
            }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                MinLevel = 900
            }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                MaxLevel = 1095
            }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                MinLevel = 1095,
                MaxLevel = 900
            }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Page = 0
            }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Per = -1
            }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Equip.SearchAsync(new EquipQuery
            {
                Subtype = EquipSubtype.Armor,
                Id = 0
            }));

            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Pz_and_stone_query_paging_is_validated()
        {
            var handler = ForbidRequests();
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Pz.SearchAsync(new PzQuery { Page = 0 }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Pz.SearchAsync(new PzQuery { Per = 0 }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Pz.SearchAsync(new PzQuery { Mount = 0 }));
            await Assert.ThrowsAsync<ArgumentException>(() => client.Pz.SearchAsync(new PzQuery { Client = " " }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Enchant.SearchStonesAsync(new StoneQuery { Page = 0 }));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Enchant.SearchStonesAsync(new StoneQuery { Per = 0 }));

            Assert.Empty(handler.Requests);
        }
    }
}
