using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API.Internal
{
    /// <summary>把 CMS 方案详情 data 对象映射为 PzPlan。</summary>
    internal static class PzParser
    {
        public static PzPlan ParsePlan(JObject data, Uri endpoint, int requestedId)
        {
            var id = JsonRead.RequiredInt(data, "id", endpoint);
            if (id != requestedId)
            {
                throw new Jx3BoxResponseException(
                    "方案 id 不匹配：请求 " + requestedId + "，响应 " + id + "：" + endpoint,
                    endpoint);
            }

            var diagnostics = new List<string>();
            var plan = new PzPlan
            {
                Id = id,
                Title = JsonRead.OptionalString(data, "title", endpoint),
                Client = JsonRead.OptionalString(data, "client", endpoint),
                GlobalLevel = JsonRead.OptionalInt(data, "global_level", endpoint),
                Mount = JsonRead.OptionalInt(data, "mount", endpoint),
                Status = JsonRead.OptionalInt(data, "status", endpoint),
                UpdatedAt = JsonRead.OptionalDateTimeOffset(data, "updated_at", endpoint),
                TalentId = JsonRead.OptionalInt(data, "talent_id", endpoint),
                Talents = new List<PzTalent>(),
                EquipList = new Dictionary<string, PzEquipment>(StringComparer.Ordinal),
                UnknownSlots = new Dictionary<string, JObject>(StringComparer.Ordinal),
                Diagnostics = diagnostics,
                Raw = data
            };

            ParseOverview(data, plan, endpoint);
            ParsePanel(data, plan, endpoint);
            ParseTalents(data, plan, endpoint);
            ParseTalentCode(data, plan, endpoint);
            ParseEquipment(data, plan, endpoint, diagnostics);

            return plan;
        }

        private static void ParseOverview(JObject data, PzPlan plan, Uri endpoint)
        {
            var overviewToken = data["overview"];
            if (JsonRead.IsNull(overviewToken))
            {
                return;
            }

            var overview = overviewToken as JObject;
            if (overview == null)
            {
                throw new Jx3BoxResponseException("字段 overview 应为对象：" + endpoint, endpoint);
            }

            plan.Score = JsonRead.OptionalInt(overview, "score", endpoint);
        }

        private static void ParsePanel(JObject data, PzPlan plan, Uri endpoint)
        {
            var panelToken = data["data"];
            if (JsonRead.IsNull(panelToken))
            {
                return;
            }

            var panel = panelToken as JObject;
            if (panel == null)
            {
                throw new Jx3BoxResponseException("字段 data 应为对象：" + endpoint, endpoint);
            }

            plan.Attributes = ParseAttributes(panel, endpoint);
        }

        private static void ParseTalents(JObject data, PzPlan plan, Uri endpoint)
        {
            var talentsToken = data["talent_pzcode"];
            if (JsonRead.IsNull(talentsToken))
            {
                return;
            }

            var array = talentsToken as JArray;
            if (array == null)
            {
                throw new Jx3BoxResponseException("字段 talent_pzcode 应为数组：" + endpoint, endpoint);
            }

            var talents = new List<PzTalent>(array.Count);
            foreach (var token in array)
            {
                var obj = token as JObject;
                if (obj == null)
                {
                    throw new Jx3BoxResponseException("字段 talent_pzcode 的元素应为对象：" + endpoint, endpoint);
                }

                talents.Add(new PzTalent(
                    JsonRead.RequiredInt(obj, "id", endpoint),
                    JsonRead.OptionalString(obj, "name", endpoint),
                    JsonRead.ReadIconId(obj["icon"])));
            }

            plan.Talents = talents;
        }

        private static void ParseTalentCode(JObject data, PzPlan plan, Uri endpoint)
        {
            var codeToken = data["talent_code"];
            if (JsonRead.IsNull(codeToken))
            {
                return;
            }

            var code = codeToken as JObject;
            if (code == null)
            {
                throw new Jx3BoxResponseException("字段 talent_code 应为对象：" + endpoint, endpoint);
            }

            plan.TalentCode = new PzTalentCode(
                JsonRead.OptionalString(code, "sq", endpoint),
                JsonRead.OptionalString(code, "xf", endpoint),
                JsonRead.OptionalString(code, "client", endpoint),
                JsonRead.OptionalString(code, "version", endpoint));
        }

        private static void ParseEquipment(JObject data, PzPlan plan, Uri endpoint, List<string> diagnostics)
        {
            var contentToken = data["content"];
            if (JsonRead.IsNull(contentToken))
            {
                return;
            }

            var content = contentToken as JObject;
            if (content == null)
            {
                throw new Jx3BoxResponseException("字段 content 应为对象：" + endpoint, endpoint);
            }

            JObject snapshot = null;
            var snapshotToken = data["snapshot"];
            if (!JsonRead.IsNull(snapshotToken))
            {
                snapshot = snapshotToken as JObject;
                if (snapshot == null)
                {
                    throw new Jx3BoxResponseException("字段 snapshot 应为对象：" + endpoint, endpoint);
                }
            }

            var equipList = new Dictionary<string, PzEquipment>(StringComparer.Ordinal);
            var unknownSlots = new Dictionary<string, JObject>(StringComparer.Ordinal);

            foreach (var property in content.Properties())
            {
                var slot = property.Name;
                if (string.Equals(slot, "FOOD", StringComparison.Ordinal))
                {
                    continue;
                }

                var slotObj = property.Value as JObject;
                if (slotObj == null)
                {
                    diagnostics.Add("部位 " + slot + " 的内容不是对象，已忽略。");
                    continue;
                }

                int prefix;
                if (!TryGetPrefix(slot, out prefix))
                {
                    if (HasEquipValue(slotObj["equip"]))
                    {
                        unknownSlots[slot] = slotObj;
                        diagnostics.Add("未知部位 " + slot + " 已保留原始信息，未加入 EquipList。");
                    }

                    continue;
                }

                var equipToken = slotObj["equip"];
                if (!HasEquipValue(equipToken))
                {
                    continue;
                }

                int equipId;
                if (!JsonRead.TryInt32(equipToken, out equipId) || equipId <= 0)
                {
                    throw new Jx3BoxResponseException("部位 " + slot + " 的 equip 不是有效的装备主键：" + endpoint, endpoint);
                }

                var equipment = new PzEquipment
                {
                    Eid = prefix.ToString(CultureInfo.InvariantCulture) + "_" + equipId.ToString(CultureInfo.InvariantCulture),
                    EquipId = equipId,
                    Strength = JsonRead.OptionalInt(slotObj, "strength", endpoint),
                    Embedding = ParseEmbedding(slotObj, slot, endpoint),
                    StoneId = JsonRead.OptionalInt(slotObj, "stone", endpoint),
                    EnchantId = JsonRead.OptionalInt(slotObj, "enchant", endpoint),
                    EnhanceId = JsonRead.OptionalInt(slotObj, "enhance", endpoint),
                    Raw = slotObj
                };

                if (snapshot != null)
                {
                    MergeSnapshot(equipment, snapshot, slot, endpoint, diagnostics);
                }

                equipList[slot] = equipment;
            }

            plan.EquipList = equipList;
            plan.UnknownSlots = unknownSlots;
        }

        private static void MergeSnapshot(
            PzEquipment equipment,
            JObject snapshot,
            string slot,
            Uri endpoint,
            List<string> diagnostics)
        {
            var snapshotSlot = snapshot[slot] as JObject;
            if (snapshotSlot == null)
            {
                return;
            }

            var equipToken = snapshotSlot["equip"];
            if (JsonRead.IsNull(equipToken))
            {
                return;
            }

            var snapshotEquip = equipToken as JObject;
            if (snapshotEquip == null)
            {
                throw new Jx3BoxResponseException("字段 snapshot." + slot + ".equip 应为对象：" + endpoint, endpoint);
            }

            var snapshotId = JsonRead.RequiredInt(snapshotEquip, "ID", endpoint);
            if (snapshotId != equipment.EquipId)
            {
                diagnostics.Add(
                    "部位 " + slot + " 的快照装备 ID " + snapshotId.ToString(CultureInfo.InvariantCulture) +
                    " 与配置装备 ID " + equipment.EquipId.ToString(CultureInfo.InvariantCulture) +
                    " 不一致，已忽略快照信息。");
                return;
            }

            equipment.Name = JsonRead.OptionalString(snapshotEquip, "Name", endpoint);
            equipment.Level = JsonRead.OptionalInt(snapshotEquip, "Level", endpoint);
            equipment.UiId = JsonRead.OptionalInt(snapshotEquip, "UiID", endpoint);

            var iconId = JsonRead.ReadIconId(snapshotEquip["_IconID"]);
            if (!iconId.HasValue)
            {
                iconId = JsonRead.ReadIconId(snapshotEquip["IconID"]);
            }

            equipment.IconId = iconId;
        }

        private static IReadOnlyList<int> ParseEmbedding(JObject slotObj, string slot, Uri endpoint)
        {
            var token = slotObj["embedding"];
            if (JsonRead.IsNull(token))
            {
                return new int[0];
            }

            var array = token as JArray;
            if (array == null)
            {
                throw new Jx3BoxResponseException("部位 " + slot + " 的 embedding 应为数组：" + endpoint, endpoint);
            }

            var levels = new int[array.Count];
            for (var i = 0; i < array.Count; i++)
            {
                int level;
                if (!JsonRead.TryInt32(array[i], out level))
                {
                    throw new Jx3BoxResponseException(
                        "部位 " + slot + " 的 embedding[" + i.ToString(CultureInfo.InvariantCulture) + "] 不是有效整数：" + endpoint,
                        endpoint);
                }

                levels[i] = level;
            }

            return levels;
        }

        private static bool TryGetPrefix(string slot, out int prefix)
        {
            switch (slot)
            {
                case PzSlots.PrimaryWeapon:
                case PzSlots.SecondaryWeapon:
                case PzSlots.TertiaryWeapon:
                    prefix = (int)EquipSubtype.Weapon;
                    return true;

                case PzSlots.Hat:
                case PzSlots.Jacket:
                case PzSlots.Belt:
                case PzSlots.Wrist:
                case PzSlots.Bottoms:
                case PzSlots.Shoes:
                    prefix = (int)EquipSubtype.Armor;
                    return true;

                case PzSlots.Necklace:
                case PzSlots.Pendant:
                case PzSlots.Ring1:
                case PzSlots.Ring2:
                    prefix = (int)EquipSubtype.Trinket;
                    return true;

                default:
                    prefix = 0;
                    return false;
            }
        }

        private static bool HasEquipValue(JToken token)
        {
            if (JsonRead.IsNull(token))
            {
                return false;
            }

            if (token.Type == JTokenType.String)
            {
                return !string.IsNullOrWhiteSpace((string)token);
            }

            int value;
            if (JsonRead.TryInt32(token, out value))
            {
                return value != 0;
            }

            return true;
        }

        private static PzAttributes ParseAttributes(JObject panel, Uri endpoint)
        {
            var attributes = new PzAttributes(panel)
            {
                Vitality = JsonRead.OptionalInt(panel, "Vitality", endpoint),
                Agility = JsonRead.OptionalInt(panel, "Agility", endpoint),
                Spirit = JsonRead.OptionalInt(panel, "Spirit", endpoint),
                Spunk = JsonRead.OptionalInt(panel, "Spunk", endpoint),
                Strength = JsonRead.OptionalInt(panel, "Strength", endpoint),
                PhysicsAttackPowerBase = JsonRead.OptionalInt(panel, "PhysicsAttackPowerBase", endpoint),
                PhysicsAttackPower = JsonRead.OptionalInt(panel, "PhysicsAttackPower", endpoint),
                PhysicsCriticalStrikeRate = JsonRead.OptionalDouble(panel, "PhysicsCriticalStrikeRate", endpoint),
                PhysicsCriticalStrike = JsonRead.OptionalInt(panel, "PhysicsCriticalStrike", endpoint),
                PhysicsCriticalDamagePowerPercent = JsonRead.OptionalDouble(panel, "PhysicsCriticalDamagePowerPercent", endpoint),
                PhysicsCriticalDamagePower = JsonRead.OptionalInt(panel, "PhysicsCriticalDamagePower", endpoint),
                PhysicsOvercomePercent = JsonRead.OptionalDouble(panel, "PhysicsOvercomePercent", endpoint),
                StrainPercent = JsonRead.OptionalDouble(panel, "StrainPercent", endpoint),
                HastePercent = JsonRead.OptionalDouble(panel, "HastePercent", endpoint),
                SurplusValue = JsonRead.OptionalInt(panel, "SurplusValue", endpoint),
                MaxHealth = JsonRead.OptionalInt(panel, "MaxHealth", endpoint),
                PhysicsShieldPercent = JsonRead.OptionalDouble(panel, "PhysicsShieldPercent", endpoint),
                LunarShieldPercent = JsonRead.OptionalDouble(panel, "LunarShieldPercent", endpoint),
                ToughnessDefCriticalPercent = JsonRead.OptionalDouble(panel, "ToughnessDefCriticalPercent", endpoint),
                DecriticalDamagePercent = JsonRead.OptionalDouble(panel, "DecriticalDamagePercent", endpoint),
                MeleeWeaponAttackSpeed = JsonRead.OptionalInt(panel, "MeleeWeaponAttackSpeed", endpoint),
                MeleeWeaponDamage = JsonRead.OptionalInt(panel, "MeleeWeaponDamage", endpoint),
                MeleeWeaponDamageRand = JsonRead.OptionalInt(panel, "MeleeWeaponDamageRand", endpoint),
                PVXAllRound = JsonRead.OptionalInt(panel, "PVXAllRound", endpoint),
                PhysicsOvercome = JsonRead.OptionalInt(panel, "PhysicsOvercome", endpoint),
                Strain = JsonRead.OptionalInt(panel, "Strain", endpoint),
                Haste = JsonRead.OptionalInt(panel, "Haste", endpoint)
            };

            return attributes;
        }
    }
}
