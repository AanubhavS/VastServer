using System.ComponentModel.DataAnnotations.Schema;

namespace TrueCastMobileAPI.Model
{
    public class UserOfflineMusic
    {
        public int Id { get; set; }

        public string? UserId { get; set; }

        public string? Music { get; set; }
        public DateTime? UploadedOn { get; set; }
    }
    public class UserOfflineMusicModel
    {

        public string? UserId { get; set; }

        public IFormFile? Music { get; set; }

    }
    public class UserOfflineMusicResult
    {
        public int Id { get; set; }
        public string? UserId { get; set; }

        public string? UserName { get; set; }

        public string? Music { get; set; }
   
        public DateTime? UploadedOn { get; set; }
    }
}
