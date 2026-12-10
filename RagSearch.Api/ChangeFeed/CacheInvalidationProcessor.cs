using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using RagSearch.Api.VectorStore.Cosmos;
using System.Text.Json;

namespace RagSearch.Api.ChangeFeed
{
    public sealed class CacheInvalidationProcessor(
        CosmosClient client,
        IOptions<CosmosOptions> cosmosOptions,
        IOptions<ChangeFeedOptions> changefeedOptions,
        ICacheGeneration generation,
        ILogger<CacheInvalidationProcessor> logger) : IHostedService
    {
        private readonly CosmosClient _client = client;
        private readonly IOptions<CosmosOptions> _cosmosOptions = cosmosOptions;

        private readonly IOptions<ChangeFeedOptions> _changeFeedOptions = changefeedOptions;

        private readonly ICacheGeneration _generation = generation;
        private ChangeFeedProcessor? _processor;
        private readonly ILogger<CacheInvalidationProcessor> _logger = logger;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var monitored = _client.GetContainer(_cosmosOptions.Value.DatabaseName, _cosmosOptions.Value.ContainerName);

            var leases = _client.GetContainer(_cosmosOptions.Value.DatabaseName, _changeFeedOptions.Value.LeaseContainerName);

            _processor = monitored
                .GetChangeFeedProcessorBuilder<JsonElement>("cache-invalidation", HandleChangesAsync)
                .WithInstanceName(Environment.MachineName)
                .WithLeaseContainer(leases)
            .WithLeaseAcquireNotification(new Container.ChangeFeedMonitorLeaseAcquireDelegate((string leaseToken) =>
            {
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Current instance released lease {leaseToken} and stopped processing it.", leaseToken);

                return Task.CompletedTask;
            }))
            .WithErrorNotification(new Container.ChangeFeedMonitorErrorDelegate((string leaseToken, Exception ex) =>
            {
                _logger.LogError(ex, "An exception was thrown while releasing {Lease}", leaseToken);

                return Task.CompletedTask;
            }))
            .Build();

            await _processor.StartAsync();
        }

        private async Task HandleChangesAsync(ChangeFeedProcessorContext ctx, IReadOnlyCollection<JsonElement> changes, CancellationToken cancellationToken)
            => await _generation.IncremenetAsync(cancellationToken);

        public Task StopAsync(CancellationToken cancellationToken) => _processor?.StopAsync() ?? Task.CompletedTask;
    }
}
