using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace TrueCastMobileAPI.Model
{
	public class ClockChannelData
	{
		public int ChannelId { get; set; }
		public string ChannelName { get; set; }
		public string Link { get; set; }
		public int CurrentListenerCount { get; set; }
		public int PeakListenerCount { get; set; }
		public bool EncoderStatus { get; set; } = false;
		public bool MetaDataStatus { get; set; } = false;
		public string  Logo { get; set; } = "";
		public string  MountPoint { get; set; } = "";
    }
}
