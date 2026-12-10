using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Options;
using RagSearch.Api.Search;

namespace RagSearch.Api.VectorStore.Cosmos
{
    public class CosmosVectorQuery(IOptions<CosmosOptions> options, CosmosClient cosmosClient, ILogger<CosmosVectorQuery> logger) : ICosmosVectorQuery
    {
        private readonly ILogger<CosmosVectorQuery> _logger = logger;
        private readonly Container _container = cosmosClient.GetDatabase(options.Value.DatabaseName)
                                                            .GetContainer(options.Value.ContainerName);

        public async Task<IReadOnlyList<SearchHit>> QueryAsync(float[] vector, int top, SearchFilter? filter = null, CancellationToken cancellationToken = default)
        {
            QueryDefinition queryDefinition = new QueryDefinition(
                """
                SELECT TOP @top
                    c.documentId,
                    c.chunkIndex,
                    c.title,
                    c.author,
                    c.fileType,
                    c.content,
                    c.version,
                    VectorDistance(c.embedding, @embedding) as similarityScore
                FROM c
                    WHERE c.activeVersion = c.version
                ORDER BY 
                    VectorDistance(c.embedding, @embedding) 
                """)
                .WithParameter("@top", top)
                .WithParameter("@embedding", vector);

            var iterator = _container.GetItemQueryIterator<SearchHit>(queryDefinition);
            
            List<SearchHit> hits = [];

            while (iterator.HasMoreResults)
            {
                var page = await iterator.ReadNextAsync(cancellationToken);

                hits.AddRange(page.Resource);

                if (_logger.IsEnabled(LogLevel.Information))
                    _logger.LogInformation("Vector query: {RequestCharge} RU, {PageCount}, {HitCount} hits, top={Top}", page.RequestCharge, page.Count, page.Count, top);
            }


            return hits;
        }
    }
}
