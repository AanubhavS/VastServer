using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TrueCastMobileAPI.Data;

namespace TrueCastMobileAPI.Model
{
    public class RequestSong
    {
        [Key]
        public int ID { get; set; }  // Primary key
        [Required(ErrorMessage = "Channel Id is required")]
        public int ChannelId { get; set; }  // Foreign key for ChannelDetails

        public string? UserID { get; set; }  // Foreign key for LoginDetail.UserID

        [Required]
        public string SongName { get; set; }

        public string? EmailPhone { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public string? DeviceId { get; set; }
        public bool IsAudio { get; set; } = false;
        public string? AudioUrl { get; set; }
        public string? Phone { get; set; }
        public string? Name { get; set; }
        public string? Message { get; set; }
        // Navigation properties
        [JsonIgnore]
        public virtual ChannelDetails ChannelDetails { get; set; }  // For ChannelId foreign key
        [JsonIgnore]
        public virtual LoginDetail LoginDetail { get; set; }  // For UserID foreign key
    }
}
