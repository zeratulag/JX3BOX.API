namespace JX3BOX.API.Internal
{
    /// <summary>三个公开服务的固定 HTTPS 根地址，来源于魔盒公共配置。</summary>
    /// <remarks>
    /// 对应<see href="https://github.com/JX3BOX/jx3box-common/blob/master/data/jx3box.json">jx3box.json</see>
    /// 中的 <c>__iconPath</c>、<c>__cms</c> 和 <c>__node</c>。
    /// </remarks>
    internal static class Endpoints
    {
        public const string IconBase = "https://icon.jx3box.com/";

        public const string CmsBase = "https://cms.jx3box.com/";

        public const string NodeBase = "https://node.jx3box.com/";
    }
}
