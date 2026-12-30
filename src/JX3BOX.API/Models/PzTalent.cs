namespace JX3BOX.API
{
    /// <summary>奇穴配置中的一项，顺序与 talent_pzcode 一致。</summary>
    public sealed class PzTalent
    {
        internal PzTalent(int id, string name, int? iconId)
        {
            Id = id;
            Name = name;
            IconId = iconId;
        }

        public int Id { get; }

        public string Name { get; }

        /// <summary>用于展示的图标 ID；缺失或 0 时为 null。</summary>
        public int? IconId { get; }
    }

    /// <summary>奇穴预设的追溯信息（talent_code）。</summary>
    public sealed class PzTalentCode
    {
        internal PzTalentCode(string sq, string xf, string client, string version)
        {
            Sq = sq;
            Xf = xf;
            Client = client;
            Version = version;
        }

        /// <summary>奇穴选择序列，例如 4,3,2,1,2,3,2,9,11；不是技能 ID。</summary>
        public string Sq { get; }

        /// <summary>心法名称。</summary>
        public string Xf { get; }

        public string Client { get; }

        public string Version { get; }
    }
}
