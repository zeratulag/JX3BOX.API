using System;

namespace JX3BOX.API
{
    /// <summary>响应正文超过 SDK 配置的大小上限，读取已中断，不返回部分结果。</summary>
    public class Jx3BoxResponseTooLargeException : Jx3BoxResponseException
    {
        /// <summary>允许的最大字节数。</summary>
        public long MaxBytes { get; }

        /// <summary>Content-Length 声明的长度；未声明时为 null。</summary>
        public long? DeclaredLength { get; }

        public Jx3BoxResponseTooLargeException(string message, Uri requestUri, long maxBytes, long? declaredLength)
            : base(message, requestUri)
        {
            MaxBytes = maxBytes;
            DeclaredLength = declaredLength;
        }
    }
}
