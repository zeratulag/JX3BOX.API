using System;

namespace JX3BOX.API
{
    /// <summary>JX3BOX.API 请求、响应解析或业务错误的基类。</summary>
    /// <remarks>本地参数校验抛出的异常为 <see cref="ArgumentException"/> 及其子类，不属于本类型。</remarks>
    public class Jx3BoxException : Exception
    {
        /// <summary>相关请求的绝对地址。</summary>
        public Uri RequestUri { get; }

        public Jx3BoxException(string message) : base(message)
        {
        }

        public Jx3BoxException(string message, Uri requestUri) : base(message)
        {
            RequestUri = requestUri;
        }

        public Jx3BoxException(string message, Uri requestUri, Exception innerException) : base(message, innerException)
        {
            RequestUri = requestUri;
        }
    }
}
