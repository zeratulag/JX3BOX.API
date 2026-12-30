using System;

namespace JX3BOX.API
{
    /// <summary>CMS 外层业务码不是 0，且不是表示未找到的 50006。</summary>
    public class Jx3BoxBusinessException : Jx3BoxException
    {
        /// <summary>CMS 外层业务码。</summary>
        public int BusinessCode { get; }

        /// <summary>CMS 外层 msg 文本，可能为空。</summary>
        public string BusinessMessage { get; }

        public Jx3BoxBusinessException(string message, Uri requestUri, int businessCode, string businessMessage)
            : base(message, requestUri)
        {
            BusinessCode = businessCode;
            BusinessMessage = businessMessage;
        }
    }
}
