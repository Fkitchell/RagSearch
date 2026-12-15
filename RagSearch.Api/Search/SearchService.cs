using RagSearch.Api.Caching;
using RagSearch.Api.ChangeFeed;
using RagSearch.Api.Embeddings;
using RagSearch.Api.VectorStore;
using StackExchange.Redis;

namespace RagSearch.Api.Search
{
    public class SearchService(
        IEmbeddingClient embeddingClient,
        IVectorStore vectorStore,
        ICacheStore cacheStore,
        ICacheGeneration generation,
        ILogger<SearchService> logger)
    {
        private readonly IEmbeddingClient _embeddingClient = embeddingClient;
        private readonly IVectorStore _vectorStore = vectorStore;
        private readonly ICacheStore _cacheStore = cacheStore;
        private readonly ICacheGeneration _generation = generation;
        private readonly ILogger<SearchService> _logger = logger;

        public async Task<IReadOnlyList<SearchHit>> SearchAsync(
            string query,
            int top,
            CancellationToken cancellationToken,
            SearchFilter? searchFilter = default)
        {
            if (top <= 0) return [];

            bool bypassCache = false;

            long? gen = null;
            string? key = string.Empty;
            try
            {
                gen = await _generation.GetAsync(cancellationToken);
            }
            catch (RedisException ex)
            {
                _logger.LogError(ex, "Encountered an error with Redis. Bypass cache.");
                bypassCache = true;
            }

            if (!bypassCache)
            {
                key = SearchCacheKey.Build(_embeddingClient.GetEmbeddingModelName(), gen.Value, query, searchFilter);
                var cached = await _cacheStore.TryGetAsync(key, cancellationToken);

                if (cached is not null)
                    return [.. cached.Take(top)];

            }

            var hits = await _vectorStore.SearchAsync(await _embeddingClient.EmbedAsync(query, cancellationToken),
                                                             SearchLimits.MaxTop,
                                                             searchFilter,
                                                             cancellationToken);

            if (hits.Count == 0)
                return [];

            if (!bypassCache)
                await _cacheStore.TrySetAsync(key, hits, SearchLimits.DefaultCacheTtl, cancellationToken);

            return [.. hits.Take(top)];
        }
    }
}
