using Newtonsoft.Json;
using RagSearch.Api.Search;
using StackExchange.Redis;

namespace RagSearch.Api.Caching
{
    public class RedisCacheStore(IConnectionMultiplexer connectionMultiplexer) : ICacheStore
    {
        private readonly IDatabase _database = connectionMultiplexer.GetDatabase();
        private readonly TimeSpan _defaultExpiration = TimeSpan.FromMinutes(10);

        public string BuildKey(string query, SearchFilter? searchFilter)
        {
            return $"search:gen:{HashCode.Combine(query, searchFilter)}";
        }

        public async Task<List<SearchHit>> GetAsync(string key, CancellationToken cancellationToken)
        {
            var cachedValue = await _database.StringGetAsync(key);

            if (cachedValue.IsNullOrEmpty)
                return null;

            return JsonConvert.DeserializeObject<List<SearchHit>?>(cachedValue);
        }

        public async Task TrySetAsync(string key, IReadOnlyList<SearchHit> hits, TimeSpan timeSpan, CancellationToken cancellationToken)
        {
            var serializedHits = JsonConvert.SerializeObject(hits);

            await _database.StringSetAsync(key, serializedHits, _defaultExpiration);
        }

        public async Task<bool> RemoveAsync(string key)
        {
            return await _database.KeyDeleteAsync(key);
        }
    }
}
