using System.Collections.Generic;

namespace JX3BOX.API
{
    /// <summary>装备查询条件（GET /equip/{subtype}）。</summary>
    public sealed class EquipQuery
    {
        /// <summary>装备类别，必须设置。</summary>
        public EquipSubtype? Subtype { get; set; }

        /// <summary>部位筛选；null 表示省略 position 参数。值仅在发送请求时转为整数。</summary>
        public EquipPosition? Position { get; set; }

        /// <summary>名称模糊搜索关键词。</summary>
        public string Name { get; set; }

        /// <summary>装备数字主键；与 position、name 等条件可同时使用。</summary>
        public int? Id { get; set; }

        /// <summary>精确品级；与 MinLevel/MaxLevel 互斥。</summary>
        public int? Level { get; set; }

        /// <summary>品级范围下限；必须与 MaxLevel 同时提供。</summary>
        public int? MinLevel { get; set; }

        /// <summary>品级范围上限；必须与 MinLevel 同时提供且不小于下限。</summary>
        public int? MaxLevel { get; set; }

        /// <summary>简化属性名（参数 attr），多项以逗号连接。</summary>
        public IEnumerable<string> Attr { get; set; }

        /// <summary>精确属性名（参数 _attr），多项以逗号连接。</summary>
        public IEnumerable<string> _Attr { get; set; }

        /// <summary>职责（参数 duty）：1 内功、2 外功、3 防御、4 治疗。</summary>
        public int? Duty { get; set; }

        /// <summary>方向（参数 pv_type）：1 PvE、2 PvP、3 PvX。</summary>
        public int? PvType { get; set; }

        /// <summary>门派（参数 BelongSchool，保留参数名大小写）。</summary>
        public string BelongSchool { get; set; }

        /// <summary>类别（参数 MagicKind，保留参数名大小写）。</summary>
        public string MagicKind { get; set; }

        /// <summary>是否限定配装器检索范围（参数 pz，原样传递）。</summary>
        public string Pz { get; set; }

        /// <summary>页码，传入时必须为正整数。</summary>
        public int? Page { get; set; }

        /// <summary>每页条数，传入时必须为正整数。</summary>
        public int? Per { get; set; }
    }
}
