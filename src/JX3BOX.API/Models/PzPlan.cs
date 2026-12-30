using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>公开配装方案详情（CMS GET /api/cms/app/pz/{id} 的 data）。</summary>
    public sealed class PzPlan
    {
        internal PzPlan()
        {
        }

        /// <summary>方案 ID，已与请求值核对。</summary>
        public int Id { get; internal set; }

        public string Title { get; internal set; }

        public string Client { get; internal set; }

        /// <summary>游戏等级（global_level）。</summary>
        public int? GlobalLevel { get; internal set; }

        /// <summary>心法 ID（mount），源值兼容数字与数字字符串。</summary>
        public int? Mount { get; internal set; }

        public int? Status { get; internal set; }

        /// <summary>更新时间，保留原始时区含义。</summary>
        public DateTimeOffset? UpdatedAt { get; internal set; }

        /// <summary>装分，仅取 overview.score；缺少概览时为 null。</summary>
        public int? Score { get; internal set; }

        /// <summary>面板属性；响应缺少面板（data 字段）时为 null。</summary>
        public PzAttributes Attributes { get; internal set; }

        /// <summary>按原始部位键索引的已装备部位；空槽与 FOOD 不包含在内。</summary>
        public IReadOnlyDictionary<string, PzEquipment> EquipList { get; internal set; }

        /// <summary>奇穴列表，保持 talent_pzcode 原始顺序；缺少时为集合为空。</summary>
        public IReadOnlyList<PzTalent> Talents { get; internal set; }

        /// <summary>奇穴预设 ID（talent_id）。</summary>
        public int? TalentId { get; internal set; }

        /// <summary>奇穴预设编码（talent_code）；缺少时为 null。</summary>
        public PzTalentCode TalentCode { get; internal set; }

        /// <summary>不认识但非空的部位原始数据，键为上游部位名。</summary>
        public IReadOnlyDictionary<string, JObject> UnknownSlots { get; internal set; }

        /// <summary>解析过程中的诊断信息，例如未知非空部位或快照 ID 冲突。</summary>
        public IReadOnlyList<string> Diagnostics { get; internal set; }

        /// <summary>原始 CMS data 对象。</summary>
        public JObject Raw { get; internal set; }
    }
}
