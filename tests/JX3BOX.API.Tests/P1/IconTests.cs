using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P1
{
    public sealed class IconTests
    {
        [Fact]
        public async Task I1_returns_png_bytes_unchanged_from_fixed_uri()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Png(TestData.Png)));
            var client = TestClient.Create(handler);

            var bytes = await client.Icon.GetAsync(2345);

            Assert.Equal(TestData.Png, bytes);
            var request = Assert.Single(handler.Requests);
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("https://icon.jx3box.com/icon/2345.png", request.Uri.AbsoluteUri);
            Assert.Null(request.Body);
        }

        [Fact]
        public async Task I2_404_html_is_not_found()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text("<html>404</html>", "text/html", HttpStatusCode.NotFound)));
            var client = TestClient.Create(handler);

            var ex = await Assert.ThrowsAsync<Jx3BoxNotFoundException>(() => client.Icon.GetAsync(99999999));
            Assert.Equal(404, ex.HttpStatusCode);
        }

        [Fact]
        public async Task I2_200_html_is_response_error()
        {
            var handler = new StubHandler((req, token) => Task.FromResult(
                Replies.Text("<html>not an icon</html>", "text/html")));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Icon.GetAsync(2345));
        }

        [Fact]
        public async Task I3_missing_content_type_is_response_error()
        {
            var handler = new StubHandler((req, token) =>
            {
                var content = new ByteArrayContent(TestData.Png);
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
            });
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Icon.GetAsync(2345));
        }

        public static IEnumerable<object[]> InvalidPngBodies()
        {
            yield return new object[] { new byte[0] };
            yield return new object[] { new byte[] { 0x89, 0x50, 0x4E, 0x47 } };
            yield return new object[] { new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A } };

            var badSignature = (byte[])TestData.Png.Clone();
            badSignature[1] = 0x00;
            yield return new object[] { badSignature };

            var truncated = new byte[20];
            Array.Copy(TestData.Png, truncated, truncated.Length);
            yield return new object[] { truncated };
        }

        [Theory]
        [MemberData(nameof(InvalidPngBodies))]
        public async Task I3_invalid_png_content_is_response_error(byte[] body)
        {
            var handler = new StubHandler((req, token) => Task.FromResult(Replies.Png(body)));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<Jx3BoxResponseException>(() => client.Icon.GetAsync(2345));
        }

        [Fact]
        public async Task I4_invalid_icon_id_is_argument_error_without_request()
        {
            var handler = new StubHandler((req, token) => throw new InvalidOperationException("不应发送请求"));
            var client = TestClient.Create(handler);

            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Icon.GetAsync(0));
            await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => client.Icon.GetAsync(-3));
            Assert.Empty(handler.Requests);
        }

        [Fact]
        public async Task I4_precanceled_token_is_cancellation_without_request()
        {
            var handler = new StubHandler((req, token) => throw new InvalidOperationException("不应发送请求"));
            var client = TestClient.Create(handler);
            var cts = new CancellationTokenSource();
            cts.Cancel();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => client.Icon.GetAsync(2345, cts.Token));
            Assert.Empty(handler.Requests);
        }
    }
}
