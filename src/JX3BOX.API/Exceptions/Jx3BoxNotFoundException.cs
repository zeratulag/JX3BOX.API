using System;

namespace JX3BOX.API
{
    /// <summary>请求的资源不存在。可能来自 HTTP 404、CMS 业务码 50006，或成功响应中的空结果。</summary>
    public class Jx3BoxNotFoundException : Jx3BoxException
    {
        /// <summary>HTTP 状态码。CMS 业务码 50006 时为 200。</summary>
        public int? HttpStatusCode { get; }

        /// <summary>CMS 业务码，例如 50006；没有业务码时为 null。</summary>
        public int? BusinessCode { get; }

        public Jx3BoxNotFoundException(string message, Uri requestUri, int? httpStatusCode, int? businessCode)
            : base(message, requestUri)
        {
            HttpStatusCode = httpStatusCode;
            BusinessCode = businessCode;
        }
    }
}
