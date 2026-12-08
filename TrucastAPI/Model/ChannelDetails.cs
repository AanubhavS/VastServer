using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Metrics;

namespace TrueCastMobileAPI.Model
{
    public class ChannelDetails
    {
        [Key]
        public int ID { get; set; }
        [Required(ErrorMessage = "Channel name is required")]
        public string ChannelName { get; set; }
        //[Required(ErrorMessage = "Description is required")]
        public string? Description { get; set; }
        [Required(ErrorMessage = "Link is required")]
        public string Link { get; set; }
        public string? Logo { get; set; }
        public string? Banner { get; set; }
        public string? PlayerLogo { get; set; }
        public string? AdBannerLeft { get; set; }
        public string? AdBannerRight { get; set; }
        public string? YoutubeLink { get; set; }
        public string? InstagramLink { get; set; }
        public string? FacebookLink { get; set; }
        public string? SnapchatLink { get; set; }
        public string? TwitterLink { get; set; }
        //[Required(ErrorMessage = "Artist is required")]
        public string? ArtistName { get; set; }
        //[Required(ErrorMessage = "Title is required")]
        public string? TitleName { get; set; }
        public bool IsActive { get; set; } = true; // Default value of true
        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public int? StreamId { get; set; }
        public string? AdLink { get; set; }
        public string TopBarColor { get; set; } = "#310525";
        public string FooterColor { get; set; } = "#27001D";
        public string BodyColor1 { get; set; } = "#E20190";
        public string BodyColor2 { get; set; } = "#0093DA";
        public string ArtistBG { get; set; } = "#000000";
        public string AdBG { get; set; } = "#000000";
        public string AlbumFontColor { get; set; } = "#FFFFFF";
        public string ArtistFontColor { get; set; } = "#FFFFFF";
		public string ListHeadingColor { get; set; } = "#FFFFFF";
		public string ListColor { get; set; } = "#414da1";
		public string PlayerBackColor { get; set; } = "#191b22";
		public string PlayerAlbumColor { get; set; } = "#3BAEFA";
		public string PlayerArtistColor { get; set; } = "#3BAEFA";
        public string TopBarIconColor { get; set; } = "#FFFFFF";
        public string? TikTokLink { get; set; }
        public string? ZipCode { get; set; }
        public Guid? ExternalGroup { get; set; }
        public string? RssFeedLink { get; set; }
		public string? PingId { get; set; }
        public bool IsStream { get; set; } = false;
        public string? Stream { get; set; }
		public string? MountPoint { get; set; }
		public string? Password { get; set; }
		public int? Port { get; set; }
		public int? Cid { get; set; }
        public string? StreamUrl { get; set; }
		public string? ContestImage { get; set; }
		public string? ContestEmail { get; set; }
		public string? ContestLink { get; set; }
		public string? Callletters { get; set; }
		public int? SSL_Port { get; set; }
		public string AppBackgroundColor { get; set; } = "#FFFFFF";
		public string? RequestSongEmail { get; set; }
	}
}
