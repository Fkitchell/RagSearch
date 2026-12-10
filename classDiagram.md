``` mermaid
classDiagram
    direction LR

    class IHostedService {
        <<interface>>
        StartAsync(ct) Task
        StopAsync(ct) Task
    }

    class CacheInvalidationProcessor {
        <<New>>
        -CosmosClient _client
        -IOptions~CosmosOptions~ _cosmos
        -IOptions~ChangeFeedOptions~ _options
        -ICacheGeneration _generation
        -ILogger _logger
        -ChangeFeedProcessor? _processor
        +StartAsync(ct) Task
        +StopAsync(ct) Task
        ~HandleChangesAsync(ctx, changes, ct) Task
    }

    class ChangeFeedOptions {
        <<New>>
        +bool Enabled
        +string ProcessorName [Required]
        +string LeaseContainerName [Required]
    }

    class CosmosOptions {
        +string Endpoint
        +string DatabaseName
        +string ContainerName
    }

    class ICacheGeneration {
        <<interface, New>>
        GetAsync(ct) Task~long~
        IncrementAsync(ct) Task~long~
    }

    class RedisCacheGeneration {
        <<New>>
        -IDatabase _database
        -const string Key = "search:gen"
        +GetAsync(ct) Task~long~
        +IncrementAsync(ct) Task~long~
    }

    class SearchService {
        <<Changed>>
        -IEmbeddingClient _embeddingClient
        -IVectorStore _vectorStore
        -ICacheStore _cacheStore
        -ICacheGeneration _generation
        +SearchAsync(query, top, ct, filter) Task
    }

    class SearchCacheKey {
        <<static, Changed>>
        +Build(model, generation, query, filter) string
    }

    class ICacheStore {
        <<interface>>
        TryGetAsync(key, ct)
        TrySetAsync(key, hits, ttl, ct)
        RemoveAsync(key, ct)
    }

    class RedisCacheStore
    class CosmosClient {
        <<SDK>>
    }
    class IConnectionMultiplexer {
        <<SDK>>
    }

    class ServiceCollectionExtensions {
        <<static, Changed>>
        +AddRedisCache() registers ICacheGeneration
        +AddChangeFeedInvalidation() New
    }

    IHostedService <|.. CacheInvalidationProcessor
    ICacheGeneration <|.. RedisCacheGeneration
    ICacheStore <|.. RedisCacheStore

    CacheInvalidationProcessor --> CosmosClient : monitored + lease containers
    CacheInvalidationProcessor --> ChangeFeedOptions
    CacheInvalidationProcessor --> CosmosOptions
    CacheInvalidationProcessor --> ICacheGeneration : IncrementAsync (write side)

    SearchService --> ICacheGeneration : GetAsync (read side)
    SearchService --> SearchCacheKey
    SearchService --> ICacheStore

    RedisCacheGeneration --> IConnectionMultiplexer
    RedisCacheStore --> IConnectionMultiplexer

    ServiceCollectionExtensions ..> CacheInvalidationProcessor : AddHostedService
    ServiceCollectionExtensions ..> RedisCacheGeneration : AddSingleton

    ```