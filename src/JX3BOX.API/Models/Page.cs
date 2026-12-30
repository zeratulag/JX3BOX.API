using System.Collections.Generic;

namespace JX3BOX.API
{
    /// <summary>分页查询结果，保留服务端返回的 total、per、pages、page 与集合。</summary>
    public sealed class Page<T>
    {
        internal Page(int total, int per, int pages, int pageNumber, IReadOnlyList<T> items)
        {
            Total = total;
            Per = per;
            Pages = pages;
            PageNumber = pageNumber;
            Items = items;
        }

        /// <summary>总数（响应字段 total）。</summary>
        public int Total { get; }

        /// <summary>每页大小（响应字段 per）。</summary>
        public int Per { get; }

        /// <summary>总页数（响应字段 pages）。</summary>
        public int Pages { get; }

        /// <summary>当前页（响应字段 page）。</summary>
        public int PageNumber { get; }

        /// <summary>当前页记录（响应字段 list）。</summary>
        public IReadOnlyList<T> Items { get; }
    }
}
