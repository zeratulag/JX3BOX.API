using System;
using System.IO;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace JX3BOX.API.Internal
{
    internal sealed class ApiRawResponse
    {
        public ApiRawResponse(byte[] body, string mediaType)
        {
            Body = body;
            MediaType = mediaType;
        }

        public byte[] Body { get; }

        public string MediaType { get; }
    }

    /// <summary>发送固定主机的绝对地址请求，处理取消、超时、传输错误、HTTP 状态和正文大小限制。</summary>
    internal sealed class ApiHttp
    {
        private readonly HttpClient http;
        private readonly Jx3BoxClientOptions options;

        public ApiHttp(HttpClient http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        public async Task<ApiRawResponse> GetAsync(
            Uri uri,
            long maxBytes,
            bool notFoundOn404,
            CancellationToken cancellationToken)
        {
            return await SendAsync(HttpMethod.Get, uri, null, maxBytes, notFoundOn404, cancellationToken).ConfigureAwait(false);
        }

        public async Task<ApiRawResponse> PostJsonAsync(
            Uri uri,
            string json,
            long maxBytes,
            CancellationToken cancellationToken)
        {
            var content = new StringContent(json, new UTF8Encoding(false), "application/json");
            return await SendAsync(HttpMethod.Post, uri, content, maxBytes, false, cancellationToken).ConfigureAwait(false);
        }

        public async Task<string> GetStringAsync(
            Uri uri,
            long maxBytes,
            bool notFoundOn404,
            CancellationToken cancellationToken)
        {
            var response = await SendAsync(HttpMethod.Get, uri, null, maxBytes, notFoundOn404, cancellationToken).ConfigureAwait(false);
            return DecodeUtf8(response.Body);
        }

        public async Task<string> PostJsonForStringAsync(
            Uri uri,
            string json,
            long maxBytes,
            CancellationToken cancellationToken)
        {
            var response = await SendAsync(HttpMethod.Post, uri, new StringContent(json, new UTF8Encoding(false), "application/json"), maxBytes, false, cancellationToken).ConfigureAwait(false);
            return DecodeUtf8(response.Body);
        }

        private static string DecodeUtf8(byte[] bytes)
        {
            var offset = bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF ? 3 : 0;
            return Encoding.UTF8.GetString(bytes, offset, bytes.Length - offset);
        }

        private async Task<ApiRawResponse> SendAsync(
            HttpMethod method,
            Uri uri,
            HttpContent content,
            long maxBytes,
            bool notFoundOn404,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();

            using (var request = new HttpRequestMessage(method, uri))
            {
                if (content != null)
                {
                    request.Content = content;
                }

                using (var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
                {
                    timeoutCts.CancelAfter(options.RequestTimeout);
                    var token = timeoutCts.Token;

                    HttpResponseMessage response = null;
                    try
                    {
                        response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);

                        if (!response.IsSuccessStatusCode)
                        {
                            var statusCode = (int)response.StatusCode;
                            var reason = response.ReasonPhrase;
                            if (statusCode == 404 && notFoundOn404)
                            {
                                throw new Jx3BoxNotFoundException("未找到请求的资源（HTTP 404）：" + uri, uri, 404, null);
                            }

                            var message = "HTTP " + statusCode + (string.IsNullOrEmpty(reason) ? string.Empty : " " + reason) + "：" + uri;
                            throw new Jx3BoxHttpException(message, uri, statusCode, reason);
                        }

                        var declared = response.Content == null ? (long?)null : response.Content.Headers.ContentLength;
                        if (declared.HasValue && declared.Value > maxBytes)
                        {
                            throw new Jx3BoxResponseTooLargeException(
                                "响应大小 " + declared.Value + " 字节超过上限 " + maxBytes + " 字节：" + uri,
                                uri,
                                maxBytes,
                                declared);
                        }

                        var body = await ReadBodyAsync(response, uri, maxBytes, token).ConfigureAwait(false);
                        var mediaType = response.Content == null ? null : response.Content.Headers.ContentType?.MediaType;
                        return new ApiRawResponse(body, mediaType);
                    }
                    catch (OperationCanceledException ex)
                    {
                        if (cancellationToken.IsCancellationRequested)
                        {
                            throw new OperationCanceledException("请求已取消。", ex, cancellationToken);
                        }

                        throw new Jx3BoxTimeoutException(
                            "请求超时（" + options.RequestTimeout.TotalSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " 秒）：" + uri,
                            uri,
                            options.RequestTimeout,
                            ex);
                    }
                    catch (Exception ex) when (ex is HttpRequestException || ex is IOException)
                    {
                        throw new Jx3BoxTransportException("网络请求失败：" + uri, uri, ex);
                    }
                    finally
                    {
                        // net48 关闭未读完的响应时可能同步等待剩余正文，不能阻塞取消路径。
                        if (response != null && token.IsCancellationRequested)
                        {
                            ObserveFailure(Task.Run(response.Dispose));
                        }
                        else
                        {
                            response?.Dispose();
                        }
                    }
                }
            }
        }

        private static void ObserveFailure(Task task)
        {
            _ = task.ContinueWith(t => { _ = t.Exception; }, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        // net48 打开响应流没有令牌参数，部分流在读取期间也不会及时处理取消。
        // 整个正文共用一次取消注册，超时后由 SendAsync 的 finally 释放响应。
        private static async Task<byte[]> ReadBodyAsync(
            HttpResponseMessage response,
            Uri uri,
            long maxBytes,
            CancellationToken token)
        {
            var canceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            using (token.Register(() => canceled.TrySetResult(true)))
            {
                var body = ReadContentAsync(response.Content, uri, maxBytes, token);
                if (await Task.WhenAny(body, canceled.Task).ConfigureAwait(false) != body)
                {
                    // 关闭响应可能让未完成的读取稍后失败，观察其异常。
                    ObserveFailure(body);
                    token.ThrowIfCancellationRequested();
                }

                return await body.ConfigureAwait(false);
            }
        }

        private static async Task<byte[]> ReadContentAsync(
            HttpContent content, Uri uri, long maxBytes, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            if (content == null)
            {
                return new byte[0];
            }

            using (var stream = await content.ReadAsStreamAsync().ConfigureAwait(false))
            using (var buffer = new MemoryStream())
            {
                if (stream == null)
                {
                    return new byte[0];
                }

                var chunk = new byte[8192];
                while (true)
                {
                    token.ThrowIfCancellationRequested();
                    var read = await stream.ReadAsync(chunk, 0, chunk.Length, token).ConfigureAwait(false);
                    token.ThrowIfCancellationRequested();
                    if (read == 0)
                    {
                        return buffer.ToArray();
                    }

                    if (buffer.Length + read > maxBytes)
                    {
                        throw new Jx3BoxResponseTooLargeException(
                            "响应正文超过上限 " + maxBytes + " 字节，已中断读取：" + uri,
                            uri,
                            maxBytes,
                            null);
                    }

                    buffer.Write(chunk, 0, read);
                }
            }
        }
    }
}
