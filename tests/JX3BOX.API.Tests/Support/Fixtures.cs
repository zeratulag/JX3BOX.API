using System.IO;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API.Tests.Support
{
    /// <summary>从测试程序集嵌入资源读取固定样本，不依赖当前目录或影子复制路径。</summary>
    internal static class Fixtures
    {
        private static string ReadResource(string fileName)
        {
            var assembly = typeof(Fixtures).Assembly;
            var resourceName = "JX3BOX.API.Tests.Fixtures." + fileName;
            using (var stream = assembly.GetManifestResourceStream(resourceName))
            {
                if (stream == null)
                {
                    var names = string.Join(", ", assembly.GetManifestResourceNames());
                    throw new FileNotFoundException(
                        "找不到嵌入资源 " + resourceName + "；可用资源：" + names);
                }

                using (var reader = new StreamReader(stream, Encoding.UTF8))
                {
                    return reader.ReadToEnd();
                }
            }
        }

        public static string ApiJson
        {
            get { return ReadResource("pz-1779563.api.json"); }
        }

        public static string WebJson
        {
            get { return ReadResource("pz-1779563.web.json"); }
        }

        public static JObject ApiObject
        {
            get { return Parse(ApiJson); }
        }

        public static JObject WebObject
        {
            get { return Parse(WebJson); }
        }

        private static JObject Parse(string json)
        {
            using (var reader = new JsonTextReader(new StringReader(json)))
            {
                reader.DateParseHandling = DateParseHandling.None;
                return JObject.Load(reader);
            }
        }
    }
}
