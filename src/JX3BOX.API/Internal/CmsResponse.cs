using System;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API.Internal
{
    /// <summary>CMS 外层响应 {code, msg, data} 的校验与错误判定。</summary>
    internal static class CmsResponse
    {
        /// <summary>
        /// 2026-12-31 实测<see href="https://cms.jx3box.com/api/cms/app/pz/99999999">不存在的方案</see>
        /// 返回 HTTP 200，外层 <c>code</c> 为 50006。
        /// </summary>
        public const int BusinessCodeNotFound = 50006;

        public static JObject ReadData(Uri endpoint, string json)
        {
            var root = JsonRead.Parse(endpoint, json) as JObject;
            if (root == null)
            {
                throw new Jx3BoxResponseException("CMS 响应应为 JSON 对象：" + endpoint, endpoint);
            }

            int code;
            if (!JsonRead.TryInt32(root["code"], out code))
            {
                throw new Jx3BoxResponseException("CMS 响应缺少有效的业务码 code：" + endpoint, endpoint);
            }

            string message = null;
            var msgToken = root["msg"];
            if (!JsonRead.IsNull(msgToken))
            {
                message = msgToken.Type == JTokenType.String ? (string)msgToken : msgToken.ToString();
            }

            if (code == BusinessCodeNotFound)
            {
                throw new Jx3BoxNotFoundException(
                    "未找到请求的资源（CMS 业务码 " + code + (string.IsNullOrEmpty(message) ? string.Empty : "：" + message) + "）：" + endpoint,
                    endpoint,
                    200,
                    code);
            }

            if (code != 0)
            {
                throw new Jx3BoxBusinessException(
                    "CMS 业务错误 " + code + (string.IsNullOrEmpty(message) ? string.Empty : "：" + message) + "：" + endpoint,
                    endpoint,
                    code,
                    message);
            }

            var data = root["data"] as JObject;
            if (data == null)
            {
                throw new Jx3BoxResponseException("CMS 成功响应缺少对象 data：" + endpoint, endpoint);
            }

            return data;
        }
    }
}
