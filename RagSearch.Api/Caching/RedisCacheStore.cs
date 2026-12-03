using Microsoft.AspNetCore.Diagnostics;
using Newtonsoft.Json;
using RagSearch.Api.Search;
using StackExchange.Redis;

namespace RagSearch.Api.Caching
{
    public class RedisCacheStore(IConnectionMultiplexer connectionMultiplexer, ILogger<RedisCacheStore> logger) : ICacheStore
    {
        private readonly IDatabase _database = connectionMultiplexer.GetDatabase();
        private readonly ILogger<RedisCacheStore> _logger = logger;

        public async Task<List<SearchHit>?> TryGetAsync(string key, CancellationToken cancellationToken)
        {
            try
            {
                var cachedValue = await _database.StringGetAsync(key).WaitAsync(cancellationToken);

                if (cachedValue.IsNullOrEmpty)
                    return null;

                return JsonConvert.DeserializeObject<List<SearchHit>>(cachedValue.ToString());
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                _logger.LogWarning(ex, "Cache read failed for {CacheKey}; treating as a miss.", key);
                return null;
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Cached value for {CacheKey} could not be deserialized; treating as a miss.", key);
                return null;
            }
        }

        public async Task TrySetAsync(string key, IReadOnlyList<SearchHit> hits, TimeSpan timeToLive, CancellationToken cancellationToken)
        {
            ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(timeToLive, TimeSpan.Zero);

            try
            {
                var serializedHits = JsonConvert.SerializeObject(hits);
                await _database.StringSetAsync(key, serializedHits,  timeToLive).WaitAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                _logger.LogWarning(ex, "Cache write failed for {CacheKey}; continuing without caching.", key);
            }
        }

        public async Task<bool> RemoveAsync(string key, CancellationToken cancellationToken)
        {
            try
            {
                return await _database.KeyDeleteAsync(key).WaitAsync(cancellationToken);
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException)
            {
                _logger.LogWarning(ex, "Cache delete failed for {CacheKey}.", key);
                return false;
            }
        }
    }
}
