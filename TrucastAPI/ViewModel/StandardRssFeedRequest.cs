namespace TrueCastMobileAPI.ViewModel
{
    public class StandardRssFeedRequest
    {
        public int ChannelId { get; set; }
        public string? TopTitle { get; set; }
        public string? TopFeed { get; set; }
        public string? BottomTitle { get; set; }
        public string? BottomFeed { get; set; }
        public bool? isTopCustom { get; set; }
        public bool? isBottomCustom { get; set; }

    }
   
}
