using System.Text.Json;

namespace RagSearch.Api.ChangeFeed
{
    public sealed class CacheInvalidationHandler(ICacheGeneration generation, ILogger<CacheInvalidationHandler> logger)
    {
        private readonly ILogger<CacheInvalidationHandler> _logger = logger;
        private readonly ICacheGeneration _generation = generation;

        public async Task HandleAsync(string leaseToken, IReadOnlyCollection<JsonElement> changes, CancellationToken cancellationToken)
        {
            if (changes.Count == 0)
                return;

            long gen = await _generation.IncremenetAsync(cancellationToken);

            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("Invalidated cache: lease {Lease}, {Count} changes, gen {Gen}", leaseToken, changes.Count, gen);
        }
    }
}
