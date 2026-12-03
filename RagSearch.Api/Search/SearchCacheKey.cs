using Newtonsoft.Json;
using System.Security.Cryptography;
using System.Text;

namespace RagSearch.Api.Search
{
    public static class SearchCacheKey
    {
        private const string SchemaVersion = "v1";

        public static string Build(string embeddingModel, string query, SearchFilter? filter)
        {
            var normalizedQuery = string.Join(' ',
                query.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

            var payLoad = JsonConvert.SerializeObject(new object?[] { normalizedQuery, filter, embeddingModel });
            var hash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(payLoad)));

            return $"search:{SchemaVersion}:{embeddingModel}:{hash}";
        }
    }
}
