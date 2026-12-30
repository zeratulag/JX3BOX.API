namespace JX3BOX.API
{
    /// <summary>公开方案列表查询条件（对应 CMS GET /api/cms/app/pz）。</summary>
    public sealed class PzQuery
    {
        /// <summary>客户端标识，默认正式服旗舰端 std。</summary>
        public string Client { get; set; } = "std";

        /// <summary>心法 ID。</summary>
        public int? Mount { get; set; }

        /// <summary>页码，传入时必须为正整数。</summary>
        public int? Page { get; set; }

        /// <summary>每页条数，传入时必须为正整数。</summary>
        public int? Per { get; set; }
    }
}
