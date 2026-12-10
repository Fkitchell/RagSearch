using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace RagSearch.Api.Search
{
    public static class SearchCacheKey
    {
        public static string Build(string embeddingModel, long gen, string query, SearchFilter? filter)
        {
            var normalizedQuery = string.Join(' ',
                query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            var payLoad = JsonConvert.SerializeObject(new object?[] { normalizedQuery, filter, embeddingModel });
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payLoad)));

            return $"search:gen:{gen}:{embeddingModel}:{hash}";
        }
    }
}
