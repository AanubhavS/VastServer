namespace TrueCastMobileAPI.Data
{
    public class StartupAds
    {
        public int Id { get; set; }

        public string? AdBanner { get; set; } 

        public string? AdLink { get; set; }    

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public DateTime UpdatedAt { get; set; } = DateTime.Now;
    }
}
