using System;

namespace JX3BOX.API
{
    /// <summary>调用方未取消但请求（含正文读取）超时。调用方主动取消时传播 <see cref="OperationCanceledException"/>。</summary>
    public class Jx3BoxTimeoutException : Jx3BoxException
    {
        /// <summary>单次请求的超时配置。</summary>
        public TimeSpan Timeout { get; }

        public Jx3BoxTimeoutException(string message, Uri requestUri, TimeSpan timeout, Exception innerException)
            : base(message, requestUri, innerException)
        {
            Timeout = timeout;
        }
    }
}
