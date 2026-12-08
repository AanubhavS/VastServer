using Microsoft.AspNetCore.Components.Routing;
using System.ComponentModel.DataAnnotations;
using System.Security.Cryptography;

namespace TrueCastMobileAPI.ViewModel
{
	public class ChannelDetailsViewModel
	{
		public int ID { get; set; }
		[Required(ErrorMessage = "Channel name is required")]
		public string ChannelName { get; set; }
		//[Required(ErrorMessage = "Description is required")]
		public string? Description { get; set; }
		[Required(ErrorMessage = "Link is required")]
		public string Link { get; set; }

		// Use IFormFile to handle image uploads
		public IFormFile? Logo { get; set; }
		public IFormFile? Banner { get; set; }
		public IFormFile? PlayerLogo { get; set; }
		public IFormFile? AdBannerLeft { get; set; }
		public IFormFile? AdBannerRight { get; set; }
		public bool isDeleteAddBanner { get; set; } = false;
		public string? YoutubeLink { get; set; }
		public string? InstagramLink { get; set; }
		public string? FacebookLink { get; set; }
		public string? SnapchatLink { get; set; }
		public string? TwitterLink { get; set; }
		//[Required(ErrorMessage = "Artist is required")]
		public string? ArtistName { get; set; }
		//[Required(ErrorMessage = "Title is required")]
		public string? TitleName { get; set; }
		public bool IsActive { get; set; } = true;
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
		public string? Stream { get; set; }
		public string? MountPoint { get; set; }
		public string? Password { get; set; }
		public int? Port { get; set; }
		public int? Cid { get; set; }
		public bool iseDeleteContest { get; set; } = false;
		public IFormFile? ContestBanner { get; set; }
		public string? ContestEmail { get; set; }
		public string? ContestLink { get; set; }
		public string? CallLetters { get; set; }
		public int? SSLPort { get; set; }
		public string AppBackgroundColor { get; set; } = "#FFFFFF";
		public string? RequestSongEmail { get; set; }
	}
	public class ChannelDetailsViewModelAdd
	{
		[Required(ErrorMessage = "Channel name is required")]
		public string ChannelName { get; set; }
		//[Required(ErrorMessage = "Description is required")]
		public string? Description { get; set; }
		[Required(ErrorMessage = "Link is required")]
		public string Link { get; set; }

		// Use IFormFile to handle image uploads
		public IFormFile? Logo { get; set; }
		public IFormFile? Banner { get; set; }
		public IFormFile? PlayerLogo { get; set; }
		public IFormFile? AdBannerLeft { get; set; }
		public IFormFile? AdBannerRight { get; set; }
		public bool isDeleteAddBanner { get; set; } = false;
		public string? YoutubeLink { get; set; }
		public string? InstagramLink { get; set; }
		public string? FacebookLink { get; set; }
		public string? SnapchatLink { get; set; }
		public string? TwitterLink { get; set; }
		public string? ArtistName { get; set; }
		public string? TitleName { get; set; }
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
		public string? Stream { get; set; }
		public string? MountPoint { get; set; }
		public string? Password { get; set; }
		public int? Port { get; set; }
		public int? Cid { get; set; }
		public bool iseDeleteContest { get; set; } = false;
		public IFormFile? ContestBanner { get; set; }
		public string? ContestEmail { get; set; }
		public string? ContestLink { get; set; }
		public string? CallLetters { get; set; }
		public int? SSLPort { get; set; }
		public string AppBackgroundColor { get; set; } = "#FFFFFF";
		public string? RequestSongEmail { get; set; }
	}
	public class ChannelPlayerSettingRequest
	{
		public int? Id { get; set; } // Primary key
		public int ChannelId { get; set; } // Foreign key to ChannelDetails

		public string MPlayeColor { get; set; } = "#310525";
		public string MAlbumColor { get; set; } = "#FFFFFF";
		public string MArtistColor { get; set; } = "#FFFFFF";
		public string MVolumeColor { get; set; } = "#FFFFFF";
		public string MPlayButtonColor { get; set; } = "#FFFFFF";
		public string MSocialIconColor { get; set; } = "#FFFFFF";

		public int? MArtistFont { get; set; }
		public int? MAlbumFont { get; set; }

	}
	public class ChannelSchedulerAddRequest
	{
		public int? Id { get; set; }
		public int ChannelId { get; set; }

		public int UserId { get; set; }

		public string? IpAddress { get; set; }

		public TimeSpan StartTime { get; set; }

		public TimeSpan EndTime { get; set; }

		public int ScheduleDay { get; set; }
		public string? ScheduleDayName { get; set; }
		public string? BgColor { get; set; }
		public string? FontColor { get; set; }

	}

	public class ChannelShowSchedulerAddRequest
	{
		public int ChannelId { get; set; }

		public string ShowName { get; set; }

		public TimeSpan StartTime { get; set; }

		public TimeSpan EndTime { get; set; }

		public int ScheduleDay { get; set; }
		public string? ScheduleDayName { get; set; }

	}


	public class ChannelListModel
	{
		public int ID { get; set; }
		public string ChannelName { get; set; }
		public string? Description { get; set; }
		public string Link { get; set; }
		public string Logo { get; set; }
		public string Banner { get; set; }
		public string? YoutubeLink { get; set; }
		public string? InstagramLink { get; set; }
		public string? FacebookLink { get; set; }
		public string? SnapchatLink { get; set; }
		public string? TwitterLink { get; set; }
		public bool IsActive { get; set; }
		public DateTime CreatedAt { get; set; }
		public string? ArtistName { get; set; }
		public string? TitleName { get; set; }
		public string PlayerLogo { get; set; }
		public string? AdBannerLeft { get; set; }
		public string? AdBannerRight { get; set; }
		public int? StreamId { get; set; }
		public string? AdLink { get; set; }
		public string TopBarColor { get; set; }
		public string FooterColor { get; set; }
		public string BodyColor1 { get; set; }
		public string BodyColor2 { get; set; }
		public string ArtistBG { get; set; }
		public string AdBG { get; set; }
		public int? ListHeading { get; set; }
		public string ListColor { get; set; }
		public string? TikTokLink { get; set; }
		public string AlbumFontColor { get; set; }
		public string ArtistFontColor { get; set; }
		public string ListHeadingColor { get; set; }
		public string PlayerBackColor { get; set; }
		public string PlayerAlbumColor { get; set; }
		public string PlayerArtistColor { get; set; }
		public string? ZipCode { get; set; }
		public string TopBarIconColor { get; set; }
		public Guid? ExternalGroup { get; set; }
		public string? UserOfflineMusic { get; set; }

    }


}
