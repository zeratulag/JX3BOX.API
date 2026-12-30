using System;

namespace JX3BOX.API.Internal
{
    /// <summary>SDK 内部默认值，仅供单元测试通过 InternalsVisibleTo 调整，不属于公开 API。</summary>
    internal sealed class Jx3BoxClientOptions
    {
        internal static readonly Jx3BoxClientOptions Default = new Jx3BoxClientOptions();

        public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(10);

        public long MaxIconBytes { get; set; } = 1024L * 1024L;

        public long MaxContentBytes { get; set; } = 8L * 1024L * 1024L;
    }
}
