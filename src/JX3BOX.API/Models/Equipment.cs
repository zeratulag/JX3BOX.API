using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>装备查询的类别，对应 /equip/{subtype} 路径片段与 EID 前缀。</summary>
    /// <remarks>
    /// 前缀与路径的对应关系来自 2026-12-30 的实测：
    /// 6 → <see href="https://node.jx3box.com/equip/weapon?client=std&amp;id=46492">weapon</see>、
    /// 7 → <see href="https://node.jx3box.com/equip/armor?client=std&amp;id=111928">armor</see>、
    /// 8 → <see href="https://node.jx3box.com/equip/trinket?client=std&amp;id=51642">trinket</see>。
    /// </remarks>
    public enum EquipSubtype
    {
        /// <summary>武器与暗器，EID 前缀 6_，路径片段 weapon。</summary>
        Weapon = 6,

        /// <summary>防具，EID 前缀 7_，路径片段 armor。</summary>
        Armor = 7,

        /// <summary>首饰，EID 前缀 8_，路径片段 trinket。</summary>
        Trinket = 8
    }

    /// <summary>装备记录（/equip/{subtype} 的 list 元素）。</summary>
    public sealed class Equipment
    {
        internal Equipment(int id, string eid, string name, int? level, int? uiId, int? iconId, JObject raw)
        {
            Id = id;
            Eid = eid;
            Name = name;
            Level = level;
            UiId = uiId;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>装备数字主键（响应字段 ID）。</summary>
        public int Id { get; }

        /// <summary>装备标识，例如 6_46492；由类别前缀与 ID 组成。</summary>
        public string Eid { get; }

        public string Name { get; }

        /// <summary>装备品级（响应字段 Level）。</summary>
        public int? Level { get; }

        /// <summary>物品总表 ID（响应字段 UiID），可进一步查询 item。</summary>
        public int? UiId { get; }

        /// <summary>图标 ID，优先取 _IconID，其次 IconID；0 或缺失时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象，包含 _Attrs、_AttrType、_Magic1Type 等属性字段。</summary>
        public JObject Raw { get; }
    }
}
