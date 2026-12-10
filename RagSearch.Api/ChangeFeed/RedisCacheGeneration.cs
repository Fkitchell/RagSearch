using StackExchange.Redis;

namespace RagSearch.Api.ChangeFeed
{
    public class RedisCacheGeneration(IConnectionMultiplexer redis) : ICacheGeneration
    {
        private readonly IDatabase _database = redis.GetDatabase();
        const string Key = "search:gen";

        public async Task<long> GetAsync(CancellationToken cancellationToken)
        {
            string? gen = await _database.StringGetAsync(Key);

            if (long.TryParse(gen, out long result))
            {
                return result;
            }
            else
                return await IncremenetAsync(cancellationToken);
        }

        public async Task<long> IncremenetAsync(CancellationToken cancellationToken) => await _database.StringIncrementAsync(Key);
    }
}
