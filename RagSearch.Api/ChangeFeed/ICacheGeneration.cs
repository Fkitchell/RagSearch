namespace RagSearch.Api.ChangeFeed
{
    public interface ICacheGeneration
    {
        Task<long> GetAsync(CancellationToken cancellationToken);
        Task<long> IncrementAsync(CancellationToken cancellationToken);
    }
}