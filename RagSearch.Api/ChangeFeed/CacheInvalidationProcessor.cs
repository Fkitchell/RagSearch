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
        CacheInvalidationHandler handler,
        ILogger<CacheInvalidationProcessor> logger) : IHostedService
    {
        private readonly CosmosClient _client = client;
        private readonly IOptions<CosmosOptions> _cosmosOptions = cosmosOptions;

        private readonly IOptions<ChangeFeedOptions> _changeFeedOptions = changefeedOptions;

        private readonly CacheInvalidationHandler _handler = handler;
        private ChangeFeedProcessor? _processor;
        private readonly ILogger<CacheInvalidationProcessor> _logger = logger;

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            var monitored = _client.GetContainer(_cosmosOptions.Value.DatabaseName, _cosmosOptions.Value.ContainerName);

            var leases = _client.GetContainer(_cosmosOptions.Value.DatabaseName, _changeFeedOptions.Value.LeaseContainerName);

            _processor = monitored
                .GetChangeFeedProcessorBuilder<JsonElement>(_changeFeedOptions.Value.ProcessorName, (ctx, changes, ct) => _handler.HandleAsync(ctx.LeaseToken, changes, ct))
                .WithInstanceName(Environment.MachineName)
                .WithLeaseContainer(leases)
            .WithLeaseAcquireNotification(new Container.ChangeFeedMonitorLeaseAcquireDelegate(leaseToken =>
            {
                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Current instance released lease {leaseToken} and stopped processing it.", leaseToken);

                return Task.CompletedTask;
            }))
            .WithErrorNotification(new Container.ChangeFeedMonitorErrorDelegate((leaseToken, ex) =>
            {
                _logger.LogError(ex, "An exception was thrown while releasing {Lease}", leaseToken);

                return Task.CompletedTask;
            }))
            .Build();

            await _processor.StartAsync();
        }

        public Task StopAsync(CancellationToken cancellationToken) => _processor?.StopAsync() ?? Task.CompletedTask;
    }
}
