using RagSearch.Api.Caching;
using RagSearch.Api.ChangeFeed;
using RagSearch.Api.Embeddings;
using RagSearch.Api.VectorStore;

namespace RagSearch.Api.Search
{
    public class SearchService(
        IEmbeddingClient embeddingClient,
        IVectorStore vectorStore,
        ICacheStore cacheStore,
        ICacheGeneration generation)
    {
        private readonly IEmbeddingClient _embeddingClient = embeddingClient;
        private readonly IVectorStore _vectorStore = vectorStore;
        private readonly ICacheStore _cacheStore = cacheStore;
        private readonly ICacheGeneration _generation = generation;

        public async Task<IReadOnlyList<SearchHit>> SearchAsync(
            string query,
            int top,
            CancellationToken cancellationToken,
            SearchFilter? searchFilter = default)
        {
            if (top <= 0) return [];

            var gen = await _generation.GetAsync(cancellationToken);
            string key = SearchCacheKey.Build(_embeddingClient.GetEmbeddingModelName(), gen, query, searchFilter);
            var cached = await _cacheStore.TryGetAsync(key, cancellationToken);

            if (cached is not null)
                return [.. cached.Take(top)];

            var hits = await _vectorStore.SearchAsync(await _embeddingClient.EmbedAsync(query, cancellationToken),
                                                             SearchLimits.MaxTop,
                                                             searchFilter,
                                                             cancellationToken);

            await _cacheStore.TrySetAsync(key, hits, SearchLimits.DefaultCacheTtl, cancellationToken);

            return [.. hits.Take(top)];
        }
    }
}
