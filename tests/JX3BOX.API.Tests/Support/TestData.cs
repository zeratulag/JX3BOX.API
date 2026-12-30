using System;

namespace JX3BOX.API.Tests.Support
{
    internal static class TestData
    {
        /// <summary>PRD 指定的 1x1 PNG，仅用于测试。</summary>
        public const string PngBase64 =
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=";

        public static readonly byte[] Png = Convert.FromBase64String(PngBase64);
    }
}
