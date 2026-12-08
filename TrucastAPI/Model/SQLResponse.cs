namespace TrueCastMobileAPI.Model
{
    /// <summary>
    /// Translation from Stored Proc Response Output
    /// </summary>
    public class SQLResponse
    {
        public int Status { get; set; }
        public string Message { get; set; }
        public string Response { get; set; }
    }
}
