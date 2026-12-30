using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>大小附魔记录（/enchant/primary 的数组元素）。</summary>
    public sealed class Enchantment
    {
        internal Enchantment(int id, string name, string uiid, int? subtype, int? iconId, JObject raw)
        {
            Id = id;
            Name = name;
            Uiid = uiid;
            Subtype = subtype;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>附魔 ID（响应字段 ID），已与请求核对。</summary>
        public int Id { get; }

        public string Name { get; }

        /// <summary>UIID 原始含义：可能是部位文字（如“帽子”）或数字字符串，不强制转为整数。</summary>
        public string Uiid { get; }

        /// <summary>文档约定：1 小附魔、2 大附魔、3 五彩石、4 五行石。</summary>
        public int? Subtype { get; }

        /// <summary>图标 ID（响应字段 icon）；缺失或 null 时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象。</summary>
        public JObject Raw { get; }
    }

    /// <summary>五彩石记录（/enchant/stone 的 list 元素）。</summary>
    public sealed class Stone
    {
        internal Stone(int id, string name, string uiid, int? stoneLevel, int? iconId, JObject raw)
        {
            Id = id;
            Name = name;
            Uiid = uiid;
            StoneLevel = stoneLevel;
            IconId = iconId;
            Raw = raw;
        }

        /// <summary>五彩石 ID（响应字段 ID），已与请求核对。</summary>
        public int Id { get; }

        public string Name { get; }

        /// <summary>UIID 原始含义，可能是数字字符串。</summary>
        public string Uiid { get; }

        /// <summary>五彩石等级（响应字段 stone_level）。</summary>
        public int? StoneLevel { get; }

        /// <summary>图标 ID（响应字段 icon）；缺失或 null 时为 null。</summary>
        public int? IconId { get; }

        /// <summary>原始记录对象，包含属性信息（如 _Attrs、Attribute1ID 等）。</summary>
        public JObject Raw { get; }
    }
}
