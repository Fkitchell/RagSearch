using System.ComponentModel.DataAnnotations;

namespace RagSearch.Api.ChangeFeed
{
    public class ChangeFeedOptions
    {
        public bool Enabled { get; set; }
        [Required]
        public string LeaseContainerName { get; set; } = string.Empty;

        [Required]
        public string ProcessorName { get; set; } = string.Empty;
    }
}
