using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TrueCastMobileAPI.Model
{
    public class RadioDashboardResponse
    {
        public int ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string Link { get; set; }
        public string Logo { get; set; }
        public string Banner { get; set; }
        public string? AdBanner { get; set; }
        public string? AdLink { get; set; }
        public int StreamId { get; set; }
        public string UserName { get; set; }
        public string PlayerBackColor { get; set; }
        public string PlayerAlbumColor { get; set; }
        public string PlayerArtistColor { get; set; }
		public string AppBackgroundColor { get; set; }
		public List<PlayedSong> PlayedSongs { get; set; } = new();
        public Guid TopRssFeedId { get; set; } = Guid.Empty;
        public string TopRssFeedTitle { get; set; } = string.Empty;
        public List<RssItem> TopRssFeedItems { get; set; } = new();
        public Guid BottomRssFeedId { get; set; } = Guid.Empty;
        public string BottomRssFeedTitle { get; set; } = string.Empty;
        public List<RssItem> BottomRssFeedItems { get; set; } = new();
        public List<string> SocialMediaPosts { get; set; } = new();

		public List<string>? VideoUrls { get; set; }

	}
    public class RssItem
    {
        public string Title { get; set; }=string.Empty;
        public string Link { get; set; } = string.Empty;
        public string Image { get; set; } = string.Empty;
        public string PubDate { get; set; } = string.Empty;
    }
   
    public class PlayedSong
    {
        public string Album { get; set; }
        public string Artist { get; set; }
        public string ImageUrl { get; set; }
    }
    public class ApiTrack
    {
        public string track { get; set; }
    }
    public class StreamTrack
    {
        public int StreamId { get; set; }
        public string Logo { get; set; }
    }
    public class SingleIntRequest
    {
        public int Id { get; set; }
    }
    public class SingleGuidRequest
    {
        public Guid RssFeedId { get; set; }
    }
    public class IntRequestList
    {
        public List<int> Ids { get; set; }
    }
    public class TrackModel
    {
        public int Id { get; set; }
        public string ChannelName { get; set; }
        public string Banner { get; set; }
        public string Logo { get; set; }
        public string Link { get; set; }
        public List<PlayedSong> PlayedSongs { get; set; } = new();
    }
    public class WeatherResult
    {
        public string Day { get; set; }
        public string Date { get; set; }
        public int? TemperatureF { get; set; }
        public string IconUrl { get; set; }
        public string Description { get; set; }
    }
    public class WeatherChannelResult
    {
        public int ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string Logo { get; set; }
        public string Banner { get; set; }
        public string Link { get; set; }
        public string? YoutubeLink { get; set; }
        public string? InstagramLink { get; set; }
        public string? FacebookLink { get; set; }
        public string? SnapchatLink { get; set; }
        public string? TwitterLink { get; set; }
        public string? TikTokLink { get; set; }
        public int StreamId { get; set; }
        public string Day { get; set; }
        public string Date { get; set; }
        public string Temperature { get; set; }
        public string IconUrl { get; set; }
        public string Description { get; set; }
        public string PlayerBackColor   { get; set; }
        public string PlayerAlbumColor  { get; set; }
        public string PlayerArtistColor { get; set; }
		public string AppBackgroundColor { get; set; }
		public string? AdBanner { get; set; }
		public string? AdLink { get; set; }
        public List<string>? VideoUrls { get; set; }
	}
}
