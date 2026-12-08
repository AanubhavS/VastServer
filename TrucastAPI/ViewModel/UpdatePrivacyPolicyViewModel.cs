using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.ViewModel
{
    public class UpdatePrivacyPolicyViewModel
    {
        public int ID { get; set; }

        [Required(ErrorMessage = "Raw Content is required")]
        public string RawContent { get; set; } = string.Empty;

        public string? HtmlContent { get; set; } = string.Empty;

        public string? CssStyles { get; set; } = string.Empty;
    }
}
