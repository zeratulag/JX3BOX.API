using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Tests.Support;
using Xunit;

namespace JX3BOX.API.Tests.P0
{
    public sealed class BodyCancellationTests
    {
        // 模拟 net48 下忽略取消令牌的正文流，先阻塞打开或首次读取，断言完成后再放行。
        private sealed class BlockedStream : MemoryStream
        {
            public readonly TaskCompletionSource<bool> Started = new TaskCompletionSource<bool>();
            public readonly TaskCompletionSource<bool> Release = new TaskCompletionSource<bool>();

            public Task BlockAsync()
            {
                Started.TrySetResult(true);
                return Release.Task;
            }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken token)
            {
                await BlockAsync().ConfigureAwait(false);
                return 0;
            }
        }

        private sealed class DelayedContent : HttpContent
        {
            private readonly BlockedStream stream;
            public readonly TaskCompletionSource<bool> Disposed = new TaskCompletionSource<bool>();

            public DelayedContent(BlockedStream stream)
            {
                this.stream = stream;
            }

            protected override async Task<Stream> CreateContentReadStreamAsync()
            {
                await stream.BlockAsync().ConfigureAwait(false);
                return stream;
            }

            protected override bool TryComputeLength(out long length)
            {
                length = 0;
                return false;
            }

            protected override Task SerializeToStreamAsync(Stream target, TransportContext context)
            {
                throw new NotSupportedException();
            }

            protected override void Dispose(bool disposing)
            {
                // net48 可能在关闭响应时同步等待剩余正文。
                if (disposing) stream.Release.Task.Wait(4000);
                base.Dispose(disposing);
                if (disposing) Disposed.TrySetResult(true);
            }
        }

        [Theory]
        [InlineData(true, true)]
        [InlineData(true, false)]
        [InlineData(false, true)]
        [InlineData(false, false)]
        public async Task Blocked_body_stops_before_release(bool opening, bool cancel)
        {
            using (var cts = new CancellationTokenSource())
            using (var stream = new BlockedStream())
            {
                var content = opening ? (HttpContent)new DelayedContent(stream) : new StreamContent(stream);
                var client = TestClient.Create(
                    (request, token) => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content }),
                    options => options.RequestTimeout = TimeSpan.FromMilliseconds(cancel ? 10000 : 200));

                var pending = client.Resource.GetItemAsync(555, cts.Token);
                try
                {
                    Assert.Same(stream.Started.Task, await Task.WhenAny(stream.Started.Task, Task.Delay(2000)));
                    if (cancel) cts.Cancel();
                    Assert.Same(pending, await Task.WhenAny(pending, Task.Delay(2000)));
                    if (cancel)
                    {
                        var ex = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => pending);
                        Assert.Equal(cts.Token, ex.CancellationToken);
                    }
                    else
                    {
                        await Assert.ThrowsAsync<Jx3BoxTimeoutException>(() => pending);
                    }
                }
                finally
                {
                    stream.Release.TrySetResult(true);
                }

                if (content is DelayedContent delayed)
                {
                    Assert.Same(delayed.Disposed.Task, await Task.WhenAny(delayed.Disposed.Task, Task.Delay(2000)));
                }
            }
        }
    }
}
