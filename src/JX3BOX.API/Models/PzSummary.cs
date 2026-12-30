using System;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API
{
    /// <summary>公开配装方案列表中的一条摘要，不包含详情面板与装分。</summary>
    public sealed class PzSummary
    {
        internal PzSummary(
            int id,
            string title,
            string client,
            int? mount,
            int? globalLevel,
            int? status,
            DateTimeOffset? updatedAt,
            JObject raw)
        {
            Id = id;
            Title = title;
            Client = client;
            Mount = mount;
            GlobalLevel = globalLevel;
            Status = status;
            UpdatedAt = updatedAt;
            Raw = raw;
        }

        public int Id { get; }

        public string Title { get; }

        public string Client { get; }

        public int? Mount { get; }

        public int? GlobalLevel { get; }

        public int? Status { get; }

        public DateTimeOffset? UpdatedAt { get; }

        /// <summary>原始列表项对象，可用于读取 id、title 以外的字段。</summary>
        public JObject Raw { get; }
    }
}
