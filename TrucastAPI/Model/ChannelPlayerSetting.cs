using System.ComponentModel.DataAnnotations;
namespace TrueCastMobileAPI.Model
{
    public class ChannelPlayerSetting
    {
        [Key]
        public int Id { get; set; } // Primary key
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
}
