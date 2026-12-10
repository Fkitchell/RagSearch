using RagSearch.Api.Search;

namespace RagSearch.Test.Search
{
    public class SearchCacheKeyTests
    {
        [Fact]
        public void SameInputs_ProduceSameKey() =>
            Assert.Equal(SearchCacheKey.Build("m", 1, "fox story", null),
                         SearchCacheKey.Build("m", 1, "fox story", null));

        [Fact]
        public void Whitespace_IsNormalized() =>
            Assert.Equal(SearchCacheKey.Build("m", 1, "fox story", null),
                         SearchCacheKey.Build("m", 1, "  fox   story ", null));

        [Fact]
        public void DifferentQuery_ProducesDifferentKey() =>
            Assert.NotEqual(SearchCacheKey.Build("m", 1, "fox", null),
                            SearchCacheKey.Build("m", 1, "wolf", null));

        [Fact]
        public void DifferentModel_ProducesDifferentKey() =>
            Assert.NotEqual(SearchCacheKey.Build("a", 1, "fox", null),
                            SearchCacheKey.Build("b", 1, "fox", null));
    }
}
