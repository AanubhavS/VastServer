using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.ViewModel
{
	public class GetRequestedSongsDto
	{
		public int ChannelId { get; set; }

		public string? UserID { get; set; }

		public string? DeviceId { get; set; }
	}
	public class RequestedSongsRadioDto
	{
        [Required(ErrorMessage = "Channel not found")]

        public int ChannelId { get; set; }

		public string? Name { get; set; }
		public string? Email { get; set; }
		public string? Phone { get; set; }
		[Required(ErrorMessage = "Please insert song name")]

        public string SongName { get; set; }
        public string? DeviceId { get; set; }
        //public string? DeviceId { get; set; }
    }
    public class GetRequestedSongsByUser
	{
		public string UserID { get; set; }
	}
    public class AudioSongRequest
    {
        [Required(ErrorMessage = "Please select channel")]
        public int ChannelId { get; set; }
		[Required(ErrorMessage = "Please upload song")]
        public IFormFile Song { get; set; }
        public string? DeviceId { get; set; }
    }
    public class AudioSongRequestV1
    {
        [Required(ErrorMessage = "Please select channel")]
        public int ChannelId { get; set; }
        [Required(ErrorMessage = "Please upload song")]
        public IFormFile Song { get; set; }
        public string? DeviceId { get; set; }
        public string? Name { get; set; }
        public string? Email { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Message { get; set; }
    }
    public class ChannelListRequestDto
    {
        public string GroupName { get; set; } = null!;
    }
}
