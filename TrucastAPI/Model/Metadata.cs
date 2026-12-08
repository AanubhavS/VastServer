using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class Metadata
    {
        [Key]
        public int ID { get; set; }

        public string? Title { get; set; }

        public string? Description { get; set; }

        public string? Artist { get; set; }
        
        public string? Url { get; set; }

        public DateTime FetchedAt { get; set; } = DateTime.Now;

        public DateTime? UpdatedAt { get; set; }

        public bool IsActive { get; set; } = true;
    }
}
