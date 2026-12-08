using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.ViewModel
{
    public class ChannelDetailRequestViewModel
    {
        [Required(ErrorMessage = "Channel ID is required")]
        public int ID { get; set; }
    }
}
