using System;
using System.Net.Http;
using System.Threading;
using JX3BOX.API.Internal;

namespace JX3BOX.API
{
    /// <summary>JX3BOX 公开只读接口的客户端入口。</summary>
    /// <remarks>在调用方复用同一个实例；实例本身无状态，可并发调用。</remarks>
    public sealed class Jx3BoxClient
    {
        private static readonly HttpClient SharedHttpClient = CreateSharedHttpClient();

        private static HttpClient CreateSharedHttpClient()
        {
            var client = new HttpClient();
            // 单次请求超时由 SDK 按请求控制；共享客户端不再叠加默认 100 秒限制。
            client.Timeout = Timeout.InfiniteTimeSpan;
            return client;
        }

        /// <summary>使用库内长生命周期 HTTP 客户端创建默认配置的客户端。</summary>
        public Jx3BoxClient() : this(SharedHttpClient, Jx3BoxClientOptions.Default)
        {
        }

        /// <summary>使用调用方提供的 HttpClient 创建客户端；不修改其配置，也不负责释放它。</summary>
        /// <param name="httpClient">外部 HttpClient，不能为 null。</param>
        public Jx3BoxClient(HttpClient httpClient) : this(httpClient, Jx3BoxClientOptions.Default)
        {
        }

        internal Jx3BoxClient(HttpClient httpClient, Jx3BoxClientOptions options)
        {
            if (httpClient == null)
            {
                throw new ArgumentNullException(nameof(httpClient));
            }

            if (options == null)
            {
                throw new ArgumentNullException(nameof(options));
            }

            var apiHttp = new ApiHttp(httpClient, options);
            Icon = new IconApi(apiHttp, options);
            Pz = new PzApi(apiHttp, options);
            Resource = new ResourceApi(apiHttp, options);
            Equip = new EquipApi(apiHttp, options);
            Enchant = new EnchantApi(apiHttp, options);
        }

        public IconApi Icon { get; }

        public PzApi Pz { get; }

        public ResourceApi Resource { get; }

        public EquipApi Equip { get; }

        public EnchantApi Enchant { get; }
    }
}
