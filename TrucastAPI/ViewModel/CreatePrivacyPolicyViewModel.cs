using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.ViewModel
{
    public class CreatePrivacyPolicyViewModel
    {

        [Required(ErrorMessage = "Content is required")]
        public string RawContent { get; set; } = string.Empty; // Not Null

        public string? HtmlContent { get; set; } = string.Empty;

        public string? CssStyles { get; set; } = string.Empty;

    }
}
