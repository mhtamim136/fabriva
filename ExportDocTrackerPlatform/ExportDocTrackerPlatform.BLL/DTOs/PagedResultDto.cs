namespace ExportDocTrackerPlatform.BLL.DTOs
{
    public class PagedResultDto<T>
    {
        public List<T> items { get; set; } = new();
        public int page { get; set; }
        public int pageSize { get; set; }
        public int totalCount { get; set; }
        public int totalPages { get; set; }
    }

    public static class PaginationHelper
    {
        public const int DefaultPage = 1;
        public const int DefaultPageSize = 20;
        public const int MaxPageSize = 100;

        public static (int Page, int PageSize) Normalize(int page, int pageSize)
        {
            var normalizedPage = page < 1 ? DefaultPage : page;
            var normalizedSize = pageSize < 1
                ? DefaultPageSize
                : (pageSize > MaxPageSize ? MaxPageSize : pageSize);
            return (normalizedPage, normalizedSize);
        }

        public static PagedResultDto<T> Create<T>(List<T> items, int page, int pageSize, int totalCount)
        {
            var totalPages = totalCount == 0
                ? 0
                : (int)Math.Ceiling(totalCount / (double)pageSize);

            return new PagedResultDto<T>
            {
                items = items,
                page = page,
                pageSize = pageSize,
                totalCount = totalCount,
                totalPages = totalPages
            };
        }
    }
}
