using System;

namespace JX3BOX.API
{
    /// <summary>服务返回了非成功的 HTTP 状态码（单条查询的 404 使用 <see cref="Jx3BoxNotFoundException"/>）。</summary>
    public class Jx3BoxHttpException : Jx3BoxException
    {
        /// <summary>HTTP 状态码。</summary>
        public int StatusCode { get; }

        /// <summary>服务返回的原因短语，可能为空。</summary>
        public string ReasonPhrase { get; }

        public Jx3BoxHttpException(string message, Uri requestUri, int statusCode, string reasonPhrase)
            : base(message, requestUri)
        {
            StatusCode = statusCode;
            ReasonPhrase = reasonPhrase;
        }
    }
}
