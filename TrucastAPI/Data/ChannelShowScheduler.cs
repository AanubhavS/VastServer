using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
namespace TrueCastMobileAPI.Data
{
    public class ChannelShowScheduler
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int ChannelId { get; set; }

        
        [Required]
        [MaxLength(20)]
        public string ShowName { get; set; }

        [Required]
        public TimeSpan StartTime { get; set; }

        [Required]
        public TimeSpan EndTime { get; set; }

        [Required]
        public int ScheduleDay { get; set; }
		public string? ScheduleDayName { get; set; }

	}
    public class ChannelSchedulerAddRequestMultiple
    {
        public int UserId { get; set; }
        public string? IpAddress { get; set; }
        public List<ChannelSchedulerTimeAddRequest> ChannelSchedulerTime { get; set; } = new();
    }

    public class ChannelSchedulerTimeAddRequest
    {
        public int ChannelId { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public int ScheduleDay { get; set; }
        public string? ScheduleDayName { get; set; }
    }

}


