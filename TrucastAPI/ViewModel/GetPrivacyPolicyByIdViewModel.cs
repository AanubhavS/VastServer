using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.ViewModel
{
    public class GetPrivacyPolicyByIdViewModel
    {
        [Required(ErrorMessage = "ID is required")]
        public int ID { get; set; }
    }
}
