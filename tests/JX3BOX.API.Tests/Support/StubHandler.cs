using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace JX3BOX.API.Tests.Support
{
    internal sealed class CapturedRequest
    {
        public HttpMethod Method { get; set; }

        public Uri Uri { get; set; }

        public string MediaType { get; set; }

        public string Body { get; set; }
    }

    /// <summary>记录请求的 HttpMessageHandler；未提供响应时直接抛错，绝不转发到真实网络。</summary>
    internal sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder;
        private readonly List<CapturedRequest> requests = new List<CapturedRequest>();

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            this.responder = responder;
        }

        public IReadOnlyList<CapturedRequest> Requests
        {
            get { return requests; }
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var captured = new CapturedRequest
            {
                Method = request.Method,
                Uri = request.RequestUri
            };

            if (request.Content != null)
            {
                captured.MediaType = request.Content.Headers.ContentType == null
                    ? null
                    : request.Content.Headers.ContentType.MediaType;
                captured.Body = await request.Content.ReadAsStringAsync().ConfigureAwait(false);
            }

            lock (requests)
            {
                requests.Add(captured);
            }

            if (responder == null)
            {
                throw new InvalidOperationException("Unexpected request: " + request.Method + " " + request.RequestUri);
            }

            return await responder(request, cancellationToken).ConfigureAwait(false);
        }
    }
}
