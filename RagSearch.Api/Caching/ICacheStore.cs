using RagSearch.Api.Search;

namespace RagSearch.Api.Caching
{
    public interface ICacheStore
    {
        Task<List<SearchHit>?> TryGetAsync(string key, CancellationToken cancellationToken);
        Task TrySetAsync(string key, IReadOnlyList<SearchHit> hits, TimeSpan timeToLive, CancellationToken cancellationToken);
        Task<bool> RemoveAsync(string key, CancellationToken cancellationToken);
    }
}
