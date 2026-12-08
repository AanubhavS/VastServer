using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class PrivacyPolicy
    {
        [Key]
        public int ID { get; set; }

        [Required(ErrorMessage = "Raw Content is required")]
        public string RawContent { get; set; } = string.Empty; // Not Null

        public string? HtmlContent { get; set; } = string.Empty;

        public string? CssStyles { get; set; } = string.Empty;

        public DateTime LastUpdated { get; set; } = DateTime.Now; // Not Null

        public bool IsActive { get; set; } = true; // by default true - Not Null
    }
}
