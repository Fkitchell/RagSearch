using Microsoft.CodeCoverage.Core;
using Microsoft.Extensions.Logging;
using RagSearch.Api.Caching;
using RagSearch.Api.ChangeFeed;
using RagSearch.Api.Embeddings;
using RagSearch.Api.Search;
using RagSearch.Api.VectorStore;

namespace RagSearch.Test.Search
{
    public class SearchServiceTests
    {
        [Fact]
        public async Task SearchTest()
        {
            // arrange
            float[] vector = [0.1f, 0.3f, 0.4f];
            string modelName = "test-embedding-model-name";
            var embeddingClient = new FakeEmbeddingClient(vector, modelName);
            long initialGen = 1;
            var expectedHits = new[]
            {
                new SearchHit { SimilarityScore = 0.91f },
                new SearchHit { SimilarityScore = 0.73f },
                new SearchHit { SimilarityScore = 0.42f }
            };

            var vectorStore = new FakeVectorStore(expectedHits);
            var cacheStore = new FakeCacheStore(new Dictionary<string, List<SearchHit>>());
            var generation = new FakeGeneration(initialGen);
            var logger = new FakeLogger<SearchService>();
            var sut = new SearchService(embeddingClient, vectorStore, cacheStore, generation, logger);

            // Act
            var results = await sut.SearchAsync("hello world!", 3, CancellationToken.None, null);

            // Assert 
            Assert.Equal(3, results.Count);
            Assert.Equal(0.91f, results[0].SimilarityScore);
            Assert.Equal(0.42f, results[2].SimilarityScore);
        }
    }

    internal class FakeGeneration(long gen) : ICacheGeneration
    {
        private long _gen = gen;

        public Task<long> GetAsync(CancellationToken cancellationToken)
        {
            return Task.FromResult(_gen);
        }

        public Task<long> IncrementAsync(CancellationToken cancellationToken)
        {
            _gen++;
            return Task.FromResult(_gen);
        }
    }

    public sealed class FakeLogger<SearchService>() : ILogger<SearchService>
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        {
            throw new NotImplementedException();
        }

        public bool IsEnabled(LogLevel logLevel)
        {
            throw new NotImplementedException();
        }

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
        {
            throw new NotImplementedException();
        }

        public void LogError(string message)
        {
            throw new NotImplementedException();
        }

        public void LogError(Exception exceptionToTrace)
        {
            throw new NotImplementedException();
        }

        public void LogInfo(string message)
        {
            throw new NotImplementedException();
        }

        public void LogVerbose(string message)
        {
            throw new NotImplementedException();
        }

        public void LogWarning(string message)
        {
            throw new NotImplementedException();
        }
    }

    public sealed class FakeEmbeddingClient(float[] vector, string embeddingModelName) : IEmbeddingClient
    {
        public string GetEmbeddingModelName() => embeddingModelName;
        public Task<float[]> EmbedAsync(string query, CancellationToken cancellationToken)
        => Task.FromResult(vector);
    }

    public sealed class FakeVectorStore(IReadOnlyList<SearchHit> hits) : IVectorStore
    {
        public Task<IReadOnlyList<SearchHit>> SearchAsync(float[] vector, int top, SearchFilter? filter, CancellationToken cancellationToken) => Task.FromResult(hits);
    }

    public sealed class FakeCacheStore(Dictionary<string, List<SearchHit>> cacheSeed) : ICacheStore
    {
        private readonly Dictionary<string, List<SearchHit>> _fakeCache = cacheSeed;

        public string BuildKey(string query, SearchFilter? searchFilter)
        {
            return $"test:id:{HashCode.Combine(query, searchFilter)}";
        }

        public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken)
        {
            return Task.FromResult(_fakeCache.Remove(key));
        }

        public Task<List<SearchHit>?> TryGetAsync(string key, CancellationToken cancellationToken)
        {
            var exisits = _fakeCache.TryGetValue(key, out List<SearchHit>? result);

            return Task.FromResult(exisits ? result : null);
        }

        public Task TrySetAsync(string key, IReadOnlyList<SearchHit> hits, TimeSpan timeSpan, CancellationToken cancellationToken)
        {
            _fakeCache.Add(key, [.. hits]);
            return Task.CompletedTask;
        }
    }
}
