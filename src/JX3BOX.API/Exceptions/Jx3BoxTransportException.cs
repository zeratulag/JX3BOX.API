using System;

namespace JX3BOX.API
{
    /// <summary>网络连接失败或传输中断。</summary>
    public class Jx3BoxTransportException : Jx3BoxException
    {
        public Jx3BoxTransportException(string message, Uri requestUri, Exception innerException)
            : base(message, requestUri, innerException)
        {
        }
    }
}
