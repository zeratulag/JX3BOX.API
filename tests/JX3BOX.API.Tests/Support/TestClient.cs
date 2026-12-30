using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;

namespace JX3BOX.API.Tests.Support
{
    internal static class TestClient
    {
        public static Jx3BoxClient Create(StubHandler handler, Action<Jx3BoxClientOptions> configure = null)
        {
            var options = new Jx3BoxClientOptions();
            if (configure != null)
            {
                configure(options);
            }

            return new Jx3BoxClient(new HttpClient(handler), options);
        }

        public static Jx3BoxClient Create(
            Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder,
            Action<Jx3BoxClientOptions> configure = null)
        {
            return Create(new StubHandler(responder), configure);
        }
    }
}
