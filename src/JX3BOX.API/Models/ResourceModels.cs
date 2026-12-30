using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>物品总表记录（resource/std/item）。</summary>
    public sealed class ItemInfo
    {
        internal ItemInfo(int itemId, string name, int? iconId, JObject raw)
        {
            ItemId = itemId;
            Name = name;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>物品总表 ID（响应字段 ItemID，已与请求核对；不是 IdKey）。</summary>
        public int ItemId { get; }

        public string Name { get; }

        /// <summary>图标 ID；缺失、空白、0 时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象。</summary>
        public JObject Raw { get; }
    }

    /// <summary>item_merged 批量查询命中的一条记录，保留复合标识。</summary>
    public sealed class MergedItem
    {
        internal MergedItem(string id, string name, int? iconId, JObject raw)
        {
            Id = id;
            Name = name;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>复合标识，例如 6_44280。</summary>
        public string Id { get; }

        public string Name { get; }

        /// <summary>图标 ID（响应字段 IconID）；缺失或 0 时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象。</summary>
        public JObject Raw { get; }
    }

    /// <summary>技能记录（resource/std/skill.{id}_{level}）。</summary>
    public sealed class SkillInfo
    {
        internal SkillInfo(int skillId, int? level, string name, int? iconId, JObject raw)
        {
            SkillId = skillId;
            Level = level;
            Name = name;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>技能 ID（响应字段 SkillID，已与请求核对）。</summary>
        public int SkillId { get; }

        /// <summary>服务实际返回的等级，可能与请求等级不同；缺失或空值时为 null。</summary>
        public int? Level { get; }

        public string Name { get; }

        /// <summary>图标 ID；缺失、空白、0 或非数字时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象。</summary>
        public JObject Raw { get; }
    }

    /// <summary>Buff 记录（resource/std/buff.{id}_{level}），以 ID 和等级共同识别。</summary>
    public sealed class BuffInfo
    {
        internal BuffInfo(int buffId, int level, string name, int? iconId, JObject raw)
        {
            BuffId = buffId;
            Level = level;
            Name = name;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>Buff ID（响应字段 BuffID，已与请求核对）。</summary>
        public int BuffId { get; }

        /// <summary>实际等级，已与请求等级核对一致。</summary>
        public int Level { get; }

        public string Name { get; }

        /// <summary>图标 ID；缺失、空白、0 或非数字时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象。</summary>
        public JObject Raw { get; }
    }
}
