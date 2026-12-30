using System;
using Xunit;

namespace JX3BOX.API.Tests.Support
{
    /// <summary>仅当环境变量 JX3BOX_LIVE_TESTS=1 时运行，否则在测试发现阶段标记为跳过。</summary>
    public sealed class LiveFactAttribute : FactAttribute
    {
        public LiveFactAttribute()
        {
            if (!string.Equals(
                Environment.GetEnvironmentVariable("JX3BOX_LIVE_TESTS"),
                "1",
                StringComparison.Ordinal))
            {
                Skip = "设置环境变量 JX3BOX_LIVE_TESTS=1 后运行在线测试。";
            }
        }
    }
}
