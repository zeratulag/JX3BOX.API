using System;

namespace JX3BOX.API
{
    /// <summary>响应正文格式错误、缺少必需字段、标识不匹配或内容不符合预期。</summary>
    public class Jx3BoxResponseException : Jx3BoxException
    {
        public Jx3BoxResponseException(string message, Uri requestUri) : base(message, requestUri)
        {
        }

        public Jx3BoxResponseException(string message, Uri requestUri, Exception innerException)
            : base(message, requestUri, innerException)
        {
        }
    }
}
