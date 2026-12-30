namespace JX3BOX.API
{
    /// <summary>五彩石检索条件（GET /enchant/stone）。</summary>
    public sealed class StoneQuery
    {
        /// <summary>第一属性名，按位置精确筛选；不排序、不重新编号。</summary>
        public string T1 { get; set; }

        /// <summary>第二属性名，按位置精确筛选；不排序、不重新编号。</summary>
        public string T2 { get; set; }

        /// <summary>第三属性名，按位置精确筛选；不排序、不重新编号。</summary>
        public string T3 { get; set; }

        /// <summary>五彩石等级，文档列为 1 至 6。</summary>
        public int? Level { get; set; }

        /// <summary>名称关键词（参数 search）。</summary>
        public string Search { get; set; }

        /// <summary>属性筛选项（参数 attr）。</summary>
        public string Attr { get; set; }

        /// <summary>页码，传入时必须为正整数。</summary>
        public int? Page { get; set; }

        /// <summary>每页条数，传入时必须为正整数。</summary>
        public int? Per { get; set; }
    }
}
