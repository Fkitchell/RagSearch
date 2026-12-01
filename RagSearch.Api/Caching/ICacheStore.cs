using RagSearch.Api.Search;

namespace RagSearch.Api.Caching
{
    public interface ICacheStore
    {
        string BuildKey(string query, SearchFilter? searchFilter);
        Task<List<SearchHit>> GetAsync(string key, CancellationToken cancellationToken);
        Task TrySetAsync(string key, IReadOnlyList<SearchHit> hits, TimeSpan timeSpan, CancellationToken cancellationToken);
        Task<bool> RemoveAsync(string key);
    }
}
