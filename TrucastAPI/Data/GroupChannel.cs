using TrueCastMobileAPI.Model;

namespace TrueCastMobileAPI.Data
{
    public class GroupChannel
    {
        public int Id { get; set; }

        public int GroupId { get; set; }
        public Group Group { get; set; }

        public int ChannelId { get; set; }
        public bool Is_Startup { get; set; }  // NEW FIELD
        public ChannelDetails Channel { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}
