using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
	public class UserDeviceTokens
	{
		[Key]
		public int ID { get; set; }
		public string? UserID { get; set; } // Foreign Key to LoginDetails

		[Required(ErrorMessage = "Device Token is required")]
		public string FcmDeviceToken { get; set; }

		public DateTime CreatedOn { get; set; } = DateTime.Now;

		public bool IsActive { get; set; } = true;

		public string? DeviceType { get; set; } // The type of device, e.g., 'Android', 'iOS', or 'Web'
		[Required(ErrorMessage = "IsNotification is required")]

		public bool IsNotification { get; set; }
	}
}
