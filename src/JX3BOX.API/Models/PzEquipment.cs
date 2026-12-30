using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>配装方案中一个已装备部位的配置，合并了同部位的 snapshot 信息。</summary>
    public sealed class PzEquipment
    {
        internal PzEquipment()
        {
        }

        /// <summary>装备标识，由部位前缀与数字主键组成，如 7_111928。</summary>
        public string Eid { get; internal set; }

        /// <summary>装备数字主键（来自 content[slot].equip）。</summary>
        public int EquipId { get; internal set; }

        /// <summary>精炼等级（content[slot].strength）。</summary>
        public int? Strength { get; internal set; }

        /// <summary>按孔位排序的五行石等级（content[slot].embedding）。</summary>
        public IReadOnlyList<int> Embedding { get; internal set; }

        /// <summary>五彩石 ID；未设置为 null。</summary>
        public int? StoneId { get; internal set; }

        /// <summary>大附魔 ID；未设置为 null。</summary>
        public int? EnchantId { get; internal set; }

        /// <summary>小附魔 ID；未设置为 null。</summary>
        public int? EnhanceId { get; internal set; }

        /// <summary>装备名称；缺少快照或快照 ID 冲突时为 null。</summary>
        public string Name { get; internal set; }

        /// <summary>装备品级；缺少快照或快照 ID 冲突时为 null。</summary>
        public int? Level { get; internal set; }

        /// <summary>装备 UIID；缺少快照或快照 ID 冲突时为 null。</summary>
        public int? UiId { get; internal set; }

        /// <summary>图标 ID，优先取快照的 _IconID；缺少时为 null。</summary>
        public int? IconId { get; internal set; }

        /// <summary>原始 content[slot] 对象。</summary>
        public JObject Raw { get; internal set; }
    }
}
