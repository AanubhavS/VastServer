using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class RSSFeedData
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public int ChannelId { get; set; }

        public string? Title { get; set; }

        public string? RssFeed { get; set; }

        public string? NewsRssFeed { get; set; }

        public bool IsStandardRss { get; set; } = false;

        public bool IsCustomRss { get; set; } = false;

        public bool IsTopRss { get; set; } = false;

        public bool IsBottomRss { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

    }
}
