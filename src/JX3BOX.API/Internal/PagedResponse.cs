using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace JX3BOX.API.Internal
{
    /// <summary>解析分页对象 {total, per, pages, page, list}。</summary>
    internal static class PagedResponse
    {
        public static Page<T> Parse<T>(JObject obj, Uri endpoint, Func<JObject, T> mapItem)
        {
            var total = JsonRead.RequiredInt(obj, "total", endpoint);
            var per = JsonRead.RequiredInt(obj, "per", endpoint);
            var pages = JsonRead.RequiredInt(obj, "pages", endpoint);
            var page = JsonRead.RequiredInt(obj, "page", endpoint);

            var list = obj["list"] as JArray;
            if (list == null)
            {
                throw new Jx3BoxResponseException("分页对象缺少数组字段 list：" + endpoint, endpoint);
            }

            var items = new List<T>(list.Count);
            foreach (var token in list)
            {
                var item = token as JObject;
                if (item == null)
                {
                    throw new Jx3BoxResponseException("分页字段 list 的元素应为对象：" + endpoint, endpoint);
                }

                items.Add(mapItem(item));
            }

            return new Page<T>(total, per, pages, page, items);
        }
    }
}
