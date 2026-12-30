using System;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using JX3BOX.API.Internal;

namespace JX3BOX.API
{
    /// <summary>图标服务：按图标 ID 下载 PNG 文件内容。</summary>
    public sealed class IconApi
    {
        private static readonly byte[] PngSignature = { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A };

        private readonly ApiHttp http;
        private readonly Jx3BoxClientOptions options;

        internal IconApi(ApiHttp http, Jx3BoxClientOptions options)
        {
            this.http = http;
            this.options = options;
        }

        /// <summary>按图标 ID 下载 PNG 文件内容。</summary>
        /// <param name="iconId">正数图标 ID。</param>
        /// <param name="cancellationToken">取消令牌。</param>
        /// <returns>校验通过后的 PNG 原始字节。</returns>
        public async Task<byte[]> GetAsync(int iconId, CancellationToken cancellationToken = default)
        {
            QueryValidation.RequirePositive(iconId, nameof(iconId), "图标 ID 必须为正整数。");

            var uri = new Uri(Endpoints.IconBase + "icon/" + iconId.ToString(CultureInfo.InvariantCulture) + ".png");
            var response = await http.GetAsync(uri, options.MaxIconBytes, true, cancellationToken).ConfigureAwait(false);
            ValidatePng(uri, response);
            return response.Body;
        }

        private static void ValidatePng(Uri uri, ApiRawResponse response)
        {
            if (!string.Equals(response.MediaType, "image/png", StringComparison.OrdinalIgnoreCase))
            {
                throw new Jx3BoxResponseException(
                    "图标响应的媒体类型应为 image/png，实际为 " + (response.MediaType ?? "(缺失)") + "：" + uri,
                    uri);
            }

            var bytes = response.Body;
            if (bytes.Length <= PngSignature.Length)
            {
                throw new Jx3BoxResponseException("图标正文为空或只剩文件签名：" + uri, uri);
            }

            for (var i = 0; i < PngSignature.Length; i++)
            {
                if (bytes[i] != PngSignature[i])
                {
                    throw new Jx3BoxResponseException("图标正文的 PNG 文件签名无效：" + uri, uri);
                }
            }

            // 基本结构校验：签名之后应有完整的 IHDR 块（长度 13、类型 IHDR），用于排除明显截断。
            if (bytes.Length < 33 ||
                bytes[8] != 0 || bytes[9] != 0 || bytes[10] != 0 || bytes[11] != 13 ||
                bytes[12] != (byte)'I' || bytes[13] != (byte)'H' || bytes[14] != (byte)'D' || bytes[15] != (byte)'R')
            {
                throw new Jx3BoxResponseException("图标正文不完整，缺少有效的 IHDR 块：" + uri, uri);
            }
        }
    }
}
