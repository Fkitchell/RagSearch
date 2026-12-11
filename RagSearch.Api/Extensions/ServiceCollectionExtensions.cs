using Azure.AI.OpenAI;
using Azure.Identity;
using Microsoft.Azure.Cosmos;
using RagSearch.Api.Caching;
using RagSearch.Api.ChangeFeed;
using RagSearch.Api.Embeddings;
using RagSearch.Api.Search;
using RagSearch.Api.VectorStore;
using RagSearch.Api.VectorStore.Cosmos;
using StackExchange.Redis;

namespace RagSearch.Api.Extensions
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddAzOpenAi(this IServiceCollection serviceCollection, IConfiguration configuration, DefaultAzureCredential credential)
        {
            var openAISection = configuration.GetSection("OpenAI");

            serviceCollection.Configure<OpenAIOptions>(openAISection);

            serviceCollection.AddSingleton(
                new AzureOpenAIClient(new Uri(openAISection.GetValue<string>("Uri") ??
                throw new InvalidOperationException("OpenAI:Uri is not configured")),
                credential));

            return serviceCollection;
        }

        public static IServiceCollection AddChangeFeedInvalidation(this IServiceCollection serviceCollection, IConfiguration configuration)
        {
            if (!configuration.GetValue("ChangeFeed:Enabled", true))
                return serviceCollection;

            serviceCollection.AddOptions<ChangeFeedOptions>()
                .Bind(configuration.GetSection("ChangeFeed"))
                .ValidateDataAnnotations()
                .ValidateOnStart();

            serviceCollection.AddSingleton<CacheInvalidationHandler>();
            serviceCollection.AddHostedService<CacheInvalidationProcessor>();

            return serviceCollection;
        }

        public static IServiceCollection AddCosmosDB(this IServiceCollection serviceCollection, IConfiguration configuration, DefaultAzureCredential credential)
        {

            var cosmosSection = configuration.GetSection("Cosmos");

            serviceCollection.Configure<CosmosOptions>(cosmosSection);

            serviceCollection.AddSingleton(_ =>
                new CosmosClient(
                    cosmosSection.GetValue<string>("Endpoint")
                        ?? throw new InvalidOperationException("Cosmos:Endpoint is not configured."),
                    credential,
                    new CosmosClientOptions
                    {
                        SerializerOptions = new CosmosSerializationOptions
                        {
                            PropertyNamingPolicy = CosmosPropertyNamingPolicy.CamelCase
                        }
                    }));

            return serviceCollection;
        }

        public static IServiceCollection AddRedisCache(this IServiceCollection serviceCollection, IConfiguration configuration, DefaultAzureCredential credential)
        {
            RedisOptions redisOptions = new();
            configuration.Bind("Redis", redisOptions);

            serviceCollection.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                ConfigurationOptions configurationOptions;

                if (!string.IsNullOrWhiteSpace(redisOptions.ConnectionString))
                {
                    configurationOptions = ConfigurationOptions.Parse(redisOptions.ConnectionString);
                }
                else if (!string.IsNullOrWhiteSpace(redisOptions.HostName))
                {

                    configurationOptions = new ConfigurationOptions() { Ssl = true };
                    configurationOptions.EndPoints.Add(redisOptions.HostName, redisOptions.Port);
                    configurationOptions.ConfigureForAzureWithTokenCredentialAsync(credential)
                        .GetAwaiter()
                        .GetResult();
                }
                else
                {
                    throw new InvalidOperationException("Configure Redis:ConnectionString (local) or Redis:HostName (Azure).");
                }
                configurationOptions.AbortOnConnectFail = false;
                return ConnectionMultiplexer.Connect(configurationOptions);
            });

            serviceCollection.AddSingleton<ICacheGeneration, RedisCacheGeneration>();
            serviceCollection.AddSingleton<ICacheStore, RedisCacheStore>();

            return serviceCollection;
        }

        public static IServiceCollection AddSearch(this IServiceCollection services)
        {
            services.AddSingleton<IEmbeddingClient, AzureOpenAiEmbeddingClient>();
            services.AddSingleton<IVectorStore, CosmosVectorStore>();
            services.AddSingleton<ICosmosVectorQuery, CosmosVectorQuery>();
            services.AddSingleton<SearchService>();

            return services;
        }
    }
}
