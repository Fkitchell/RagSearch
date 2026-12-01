namespace RagSearch.Api.Caching
{
    internal class RedisOptions
    {
        public string? ConnectionString { get; set; }
        public string? HostName { get; set; }
        public int Port { get; set; }
    }
}