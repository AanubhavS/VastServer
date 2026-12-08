using System.ComponentModel.DataAnnotations;
namespace TrueCastMobileAPI.Data
{
	public class ChannelScheduler
	{
		[Key]
		public int Id { get; set; }

		[Required]
		public int ChannelId { get; set; }

		[Required]
		public int UserId { get; set; }


		[MaxLength(20)]
		public string? IpAddress { get; set; }

		[Required]
		public TimeSpan StartTime { get; set; }

		[Required]
		public TimeSpan EndTime { get; set; }

		[Required]
		public int ScheduleDay { get; set; }
		public string? ScheduleDayName { get; set; }

		public string? BgColor { get; set; }

		public string? FontColor { get; set; }

	}

}


