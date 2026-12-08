using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class NotificationRequest
    {
        public string FcmDeviceToken { get; set; }
        //public string? Title { get; set; }
        //public string? Message { get; set; }
        public string? DeviceType { get; set; }

        public bool? IsNotification { get; set; }
    }
    public class MapChannelRequest
    {
       public int ChannelId { get; set; }
        public int UserId { get; set; }
      }
    public class MapChannelRequestMultiple
    {
        public List<int> ChannelId { get; set; }
        public int UserId { get; set; }
    }
	public class MapChannelRequestMultipleV2
	{
		public List<int> ChannelId { get; set; }
		public string Name { get; set; }
		public string Email { get; set; }
		public string PHone { get; set; }
	}
	public class ExternalMapChannelRequest
    {
        public string ExternalUserId { get; set; }
        public List<int> ChannelId { get; set; }
    }
	public class ContestNotification
	{

		public int ChannelId { get; set; }

		public string? UserName { get; set; }

		public string? UserEmail { get; set; }
		public string? UserPhone { get; set; }

	}
}
