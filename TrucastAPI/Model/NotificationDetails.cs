using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class NotificationDetails
    {
        [Key]
        public int ID { get; set; }

        public string? Title { get; set; }

        public string? Message { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.Now;
        public string? Images { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
