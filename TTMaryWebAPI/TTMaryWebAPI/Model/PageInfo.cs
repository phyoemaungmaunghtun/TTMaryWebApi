namespace TTMaryWebAPI.Model
{
    public class PageInfo
    {
        public int pageNum { get; set; }

        public int pageCount { get; set; }

        public int totalCount { get; set; }
    }

    public class PagedResult<T>
    {
        public PageInfo PageInfo { get; set; } = default!;
        public IReadOnlyList<T> Data { get; set; } = default!;
    }

}
