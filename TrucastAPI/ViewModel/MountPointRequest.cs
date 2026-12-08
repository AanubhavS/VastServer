namespace TrueCastMobileAPI.ViewModel
{
	public class MountPointRequest
	{
		public string mount { get; set; }
		public int port { get; set; }
		public string password { get; set; }
		public string cid { get; set; }
		public int ssl_port { get; set; }
	}
	public class MountPointResponse
	{
		public string message { get; set; }
		public string status { get; set; }
	}
}
