using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;

namespace JX3BOX.API.Tests.Support
{
    internal static class Replies
    {
        private static readonly Encoding Utf8NoBom = new UTF8Encoding(false);

        public static HttpResponseMessage Json(string json, HttpStatusCode status = HttpStatusCode.OK)
        {
            return new HttpResponseMessage(status)
            {
                Content = new StringContent(json, Utf8NoBom, "application/json")
            };
        }

        public static HttpResponseMessage Text(string text, string mediaType, HttpStatusCode status = HttpStatusCode.OK)
        {
            var content = new StringContent(text, Utf8NoBom);
            content.Headers.ContentType = new MediaTypeHeaderValue(mediaType);
            return new HttpResponseMessage(status) { Content = content };
        }

        public static HttpResponseMessage Png(byte[] bytes, HttpStatusCode status = HttpStatusCode.OK)
        {
            var content = new ByteArrayContent(bytes);
            content.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            return new HttpResponseMessage(status) { Content = content };
        }
    }
}
