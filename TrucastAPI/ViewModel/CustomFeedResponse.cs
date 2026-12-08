using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class CustomFeedResponse
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public Guid RSSFeedId { get; set; }

        public int ChannelId { get; set; }

        public string? Title { get; set; }

        public string? RssImage { get; set; }

        public string? Headline { get; set; }

        public string? RssDescription { get; set; }

        public string? Link { get; set; }

        public string? PublishedDate { get; set; }

    }
}
