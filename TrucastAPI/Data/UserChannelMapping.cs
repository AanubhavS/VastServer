using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Data
{
    public class UserChannelMapping
    {
        public int ID { get; set; }

        public int? UserID { get; set; }

        public int ChannelID { get; set; }

        public DateTime CreatedOn { get; set; } = DateTime.Now;

        public bool IsActive { get; set; }=true;
        public bool IsExternalUser { get; set; } = false;
        public string? ExternalUserId { get; set; }
    }
}
