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
                        try
                        {
                            response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException ex)
                        {
                            ThrowIfCanceledOrTimeout(uri, cancellationToken, timeoutCts, ex);
                        }
                        catch (HttpRequestException ex)
                        {
                            throw new Jx3BoxTransportException("网络请求失败：" + uri, uri, ex);
                        }
                        catch (IOException ex)
                        {
                            throw new Jx3BoxTransportException("网络请求失败：" + uri, uri, ex);
                        }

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

                        var body = await ReadBodyAsync(response, uri, maxBytes, cancellationToken, timeoutCts, token).ConfigureAwait(false);
                        var mediaType = response.Content == null ? null : response.Content.Headers.ContentType?.MediaType;
                        return new ApiRawResponse(body, mediaType);
                    }
                    finally
                    {
                        if (response != null)
                        {
                            response.Dispose();
                        }
                    }
                }
            }
        }

        private async Task<byte[]> ReadBodyAsync(
            HttpResponseMessage response,
            Uri uri,
            long maxBytes,
            CancellationToken cancellationToken,
            CancellationTokenSource timeoutCts,
            CancellationToken token)
        {
            if (response.Content == null)
            {
                return new byte[0];
            }

            try
            {
                using (var stream = await response.Content.ReadAsStreamAsync().ConfigureAwait(false))
                using (var buffer = new MemoryStream())
                {
                    if (stream == null)
                    {
                        return new byte[0];
                    }

                    var chunk = new byte[8192];
                    while (true)
                    {
                        int read;
                        try
                        {
                            read = await stream.ReadAsync(chunk, 0, chunk.Length, token).ConfigureAwait(false);
                        }
                        catch (OperationCanceledException ex)
                        {
                            ThrowIfCanceledOrTimeout(uri, cancellationToken, timeoutCts, ex);
                            throw;
                        }
                        catch (IOException ex)
                        {
                            throw new Jx3BoxTransportException("读取响应正文失败：" + uri, uri, ex);
                        }
                        catch (HttpRequestException ex)
                        {
                            throw new Jx3BoxTransportException("读取响应正文失败：" + uri, uri, ex);
                        }

                        if (read == 0)
                        {
                            break;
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

                    return buffer.ToArray();
                }
            }
            catch (IOException ex)
            {
                throw new Jx3BoxTransportException("读取响应正文失败：" + uri, uri, ex);
            }
        }

        private void ThrowIfCanceledOrTimeout(
            Uri uri,
            CancellationToken cancellationToken,
            CancellationTokenSource timeoutCts,
            OperationCanceledException inner)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw new OperationCanceledException("请求已取消。", inner, cancellationToken);
            }

            throw new Jx3BoxTimeoutException(
                "请求超时（" + options.RequestTimeout.TotalSeconds.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture) + " 秒）：" + uri,
                uri,
                options.RequestTimeout,
                inner);
        }
    }
}
