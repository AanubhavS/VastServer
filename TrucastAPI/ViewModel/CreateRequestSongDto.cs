namespace TrueCastMobileAPI.ViewModel
{
    public class CreateRequestSongDto
    {
        public int ChannelId { get; set; }

        public string? UserID { get; set; }

        public string? DeviceId { get; set; }

        public string SongName { get; set; }

        public string EmailPhone { get; set; }
    }
}
