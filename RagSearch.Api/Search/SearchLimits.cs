namespace RagSearch.Api.Search
{
    public static class SearchLimits
    {
        public const int MaxTop = 20;
        public static readonly TimeSpan DefaultCacheTtl = TimeSpan.FromMinutes(10);
    }
}
