namespace TrueCastMobileAPI.ViewModel
{
    public class CustomRssFeedRequest
    {
        public Guid? Id { get; set; }
        public string? MainTitle { get; set; }
        public int ChannelId { get; set; }
        public bool IsTop { get; set; }
        public bool IsBottom { get; set; }
       public IFormFile? Image { get; set; }
        public string? Title { get; set; }
        public string? Headline { get; set; }
        public string? Description { get; set; }
        public string? Link { get; set; }
        public DateTime? PublishedDate { get; set; }
    }
}
