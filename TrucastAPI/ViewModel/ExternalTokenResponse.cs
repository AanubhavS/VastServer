namespace TrueCastMobileAPI.ViewModel
{
    public class ExternalTokenResponse
    {   
        public string UserId { get; set; }
        public string UserEmail { get; set; }
        public string UserRole { get; set; }
        public List<int> ChannelIds { get; set; }= new List<int>();
        public string UserName { get; set; }
    }
}
