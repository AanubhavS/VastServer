namespace TrueCastMobileAPI.ViewModel
{
    public class FullChannelDetailsDto
    {
        public int ChannelId { get; set; }
        public string ChannelName { get; set; }
        public string? Description { get; set; }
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
        public string? ArtistName { get; set; }
        public string? TitleName { get; set; }
        public bool IsActive { get; set; }
        public DateTime CreatedAt { get; set; }

        public int? StreamId { get; set; }
        public string? AdLink { get; set; }

        public string TopBarColor { get; set; }
        public string FooterColor { get; set; }
        public string BodyColor1 { get; set; }
        public string BodyColor2 { get; set; }
        public string ArtistBG { get; set; }
        public string AdBG { get; set; }
        public string AlbumFontColor { get; set; }
        public string ArtistFontColor { get; set; }
        public string ListHeadingColor { get; set; }
        public string ListColor { get; set; }
        public string PlayerBackColor { get; set; }
        public string PlayerAlbumColor { get; set; }
        public string PlayerArtistColor { get; set; }

        public string TopBarIconColor { get; set; }
        public string? TikTokLink { get; set; }
        public string? ZipCode { get; set; }
        public Guid? ExternalGroup { get; set; }
        public string? RssFeedLink { get; set; }
        public string? PingId { get; set; }

        public bool IsStream { get; set; }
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

        public bool IsStartup { get; set; } // From GroupChannels
    }

}
