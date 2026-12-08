namespace TrueCastMobileAPI.ViewModel
{
    public class MetadataViewModel
    {
        public string? Url { get; set; }
    }
	public class ClockStatus
	{
		public bool EncoderStatus { get; set; } = false;
		public bool MetaStatus { get; set; } = false;
	}
}
