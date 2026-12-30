namespace JX3BOX.API
{
    /// <summary>大小附魔检索条件（GET /enchant/primary）。</summary>
    public sealed class EnchantQuery
    {
        /// <summary>部位筛选；null 表示省略 position 参数。值仅在发送请求时转为整数。</summary>
        public EquipPosition? Position { get; set; }

        /// <summary>名称关键词（参数 search）。</summary>
        public string Search { get; set; }

        /// <summary>文档约定：1 小附魔、2 大附魔、3 五彩石、4 五行石。</summary>
        public int? Subtype { get; set; }
    }
}
