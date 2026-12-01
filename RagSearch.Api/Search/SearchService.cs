using RagSearch.Api.Caching;
using RagSearch.Api.Embeddings;
using RagSearch.Api.VectorStore;

namespace RagSearch.Api.Search
{
    public class SearchService(IEmbeddingClient embeddingClient, IVectorStore vectorStore, ICacheStore cacheStore)
    {
        private readonly IEmbeddingClient _embeddingClient = embeddingClient;
        private readonly IVectorStore _vectorStore = vectorStore;
        private readonly ICacheStore _cacheStore = cacheStore;

        public async Task<IReadOnlyList<SearchHit>> SearchAsync(
            string query,
            int top,
            CancellationToken cancellationToken,
            SearchFilter? searchFilter = default)
        {
            string key = _cacheStore.BuildKey(query, searchFilter);
            var cached = await _cacheStore.GetAsync(key, cancellationToken);

            if (cached is not null)
                return cached.Take(top).ToList();

            var hits = await _vectorStore.SearchAsync(await _embeddingClient.EmbedAsync(query, cancellationToken),
                                                             top,
                                                             searchFilter,
                                                             cancellationToken);

            await _cacheStore.TrySetAsync(key, hits, TimeSpan.FromMinutes(10), cancellationToken);

            return hits;
        }
    }
}
