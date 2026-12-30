using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P0
{
    public sealed class ErrorHandlingTests
    {
        [Fact]
        public async Task PreCanceled_token_throws_before_any_request()
        {
            var handler = new StubHandler((req, token) => throw new InvalidOperationException("不应发送请求"));
            var client = TestClient.Create(handler);
            var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Icon.GetAsync(2345, cts.Token));
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Pz.GetAsync(1779563, cts.Token));
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task Cancellation_during_transfer_propagates_OperationCanceledException()
        {
            var started = new TaskCompletionSource<bool>();
            var handler = new StubHandler(async (req, token) =>
            {
                started.TrySetResult(true);
                await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            var client = TestClient.Create(handler);
            var cts = new CancellationTokenSource();

            var task = client.Pz.GetAsync(1779563, cts.Token);
            await started.Task;
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
            Assert.Single(handler.Requests);
        }

        [Fact]
        public async Task Timeout_is_reported_as_Jx3BoxTimeoutException_not_cancellation()
        {
            var handler = new StubHandler(async (req, token) =>
            {
                await Task.Delay(Timeout.Infinite, token).ConfigureAwait(false);
                return new HttpResponseMessage(HttpStatusCode.OK);
            });
            var client = TestClient.Create(handler, options => options.RequestTimeout = TimeSpan.FromMilliseconds(80));

            var ex = await Assert.ThrowsAsync<Jx3BoxTimeoutException>(() => client.Pz.GetAsync(1779563));
            Assert.Equal(TimeSpan.FromMilliseconds(80), ex.Timeout);
            Assert.Contains("cms.jx3box.com", ex.RequestUri.ToString());
        }

        [Fact]
        public async Task Connection_failure_is_reported_as_transport_error()
        {
            var handler = new StubHandler((req, token) => throw new HttpRequestException("connection refused"));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxTransportException>(() => client.Icon.GetAsync(2345));
            Assert.IsType<HttpRequestException>(ex.InnerException);
        }

        [Theory]
        [InlineData(403)]
        [InlineData(429)]
        [InlineData(500)]
        [InlineData(503)]
        public async Task Http_error_status_keeps_status_and_does_not_report_json_error(int status)
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text("<html>error</html>", "text/html", (HttpStatusCode)status)));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxHttpException>(() => client.Pz.GetAsync(1779563));
            Assert.Equal(status, ex.StatusCode);
            Assert.NotNull(ex.RequestUri);
        }

        [Fact]
        public async Task Http_404_on_single_query_is_not_found()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text("<html>404</html>", "text/html", HttpStatusCode.NotFound)));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() => client.Pz.GetAsync(1779563));
            Assert.Equal(404, ex.HttpStatusCode);
            Assert.Null(ex.BusinessCode);
        }

        [Fact]
        public async Task Http_404_on_collection_query_is_http_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text("<html>404</html>", "text/html", HttpStatusCode.NotFound)));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxHttpException>(() => client.Pz.SearchAsync(new PzQuery()));
            Assert.Equal(404, ex.StatusCode);
        }

        [Fact]
        public async Task Cms_50006_is_not_found_with_http_200_and_business_code()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"code\":50006,\"msg\":\"方案不存在\",\"data\":null}")));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() => client.Pz.GetAsync(99999999));
            Assert.Equal(200, ex.HttpStatusCode);
            Assert.Equal(50006, ex.BusinessCode);
        }

        [Fact]
        public async Task Cms_other_nonzero_code_is_business_error_not_not_found()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"code\":40001,\"msg\":\"无权读取\",\"data\":null}")));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxBusinessException>(() => client.Pz.GetAsync(1779563));
            Assert.Equal(40001, ex.BusinessCode);
            Assert.Equal("无权读取", ex.BusinessMessage);
        }

        [Fact]
        public async Task Cms_missing_code_is_response_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"msg\":\"Success\",\"data\":{\"id\":1779563}}")));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Pz.GetAsync(1779563));
        }

        [Fact]
        public async Task Cms_missing_data_object_is_response_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Json("{\"code\":0,\"msg\":\"Success\",\"data\":null}")));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Pz.GetAsync(1779563));
        }

        [Theory]
        [InlineData("not json")]
        [InlineData("{\"code\":0,\"msg\":\"Success\",\"data\":{")]
        [InlineData("<html>oops</html>")]
        public async Task Malformed_or_truncated_body_is_response_error(string body)
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text(body, "application/json")));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Pz.GetAsync(1779563));
            Assert.Contains("cms.jx3box.com", ex.RequestUri.ToString());
        }

        [Fact]
        public async Task Response_exactly_at_limit_is_allowed()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Png(TestData.Png)));
            var client = TestClient.Create(handler, options => options.MaxIconBytes = TestData.Png.Length);

            var bytes = await client.Icon.GetAsync(2345);
            Assert.Equal(TestData.Png, bytes);
        }

        [Fact]
        public async Task Declared_content_length_over_limit_is_rejected()
        {
            var handler = new StubHandler((req, token) =>
            {
                var response = Replies.Png(TestData.Png);
                response.Content.Headers.ContentLength = 4096;
                return Task.FromResult(response);
            });
            var client = TestClient.Create(handler, options => options.MaxIconBytes = 1024);

            var ex = await Assert.ThrowsAsync<Jx3BoxResponseTooLargeException>(() => client.Icon.GetAsync(2345));
            Assert.Equal(1024, ex.MaxBytes);
            Assert.Equal(4096, ex.DeclaredLength);
        }

        [Fact]
        public async Task Actual_body_over_limit_without_content_length_is_rejected()
        {
            var body = new byte[200];
            Array.Copy(TestData.Png, body, TestData.Png.Length);

            var handler = new StubHandler((req, token) =>
            {
                var content = new StreamContent(new NonSeekableStream(body));
                content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });
            var client = TestClient.Create(handler, options => options.MaxIconBytes = 100);

            var ex = await Assert.ThrowsAsync<Jx3BoxResponseTooLargeException>(() => client.Icon.GetAsync(2345));
            Assert.Equal(100, ex.MaxBytes);
            Assert.Null(ex.DeclaredLength);
        }

        [Fact]
        public async Task Timeout_during_body_read_is_reported_as_timeout()
        {
            var handler = new StubHandler((req, token) =>
            {
                var content = new StreamContent(new SlowStream());
                content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });
            var client = TestClient.Create(handler, options => options.RequestTimeout = TimeSpan.FromMilliseconds(80));

            await Assert.ThrowsAsync<Jx3BoxTimeoutException>(() => client.Icon.GetAsync(2345));
        }

        [Fact]
        public async Task External_httpclient_configuration_is_unchanged_and_not_disposed()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Json(Fixtures.ApiJson)));
            var baseAddress = new Uri("http://example.invalid/base/");
            var timeout = TimeSpan.FromSeconds(42);
            var http = new HttpClient(handler)
            {
                BaseAddress = baseAddress,
                Timeout = timeout
            };
            http.DefaultRequestHeaders.Add("X-Custom", "1");

            var client = new Jx3BoxClient(http);
            var plan = await client.Pz.GetAsync(1779563);

            Assert.Equal(1779563, plan.Id);
            Assert.Equal(baseAddress, http.BaseAddress);
            Assert.Equal(timeout, http.Timeout);
            Assert.Equal("1", http.DefaultRequestHeaders.GetValues("X-Custom").First());
            var request = Assert.Single(handler.Requests);
            Assert.Equal("https://cms.jx3box.com/api/cms/app/pz/1779563", request.Uri.AbsoluteUri);

            var reply = await http.GetAsync("https://example.invalid/still-alive");
            Assert.Equal(HttpStatusCode.OK, reply.StatusCode);
        }

        [Fact]
        public void Null_httpclient_is_rejected()
        {
            Assert.Throws<ArgumentNullException>(() => new Jx3BoxClient(null));
        }
    }
}
