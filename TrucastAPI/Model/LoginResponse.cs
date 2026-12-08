namespace TrueCastMobileAPI.Model
{
    public class LoginResponse
    {
        public string UserId { get; set; }
        public string Password { get; set; }
        public string UserEmail { get; set; }
        public string UserType { get; set; }
        public string UserRole { get; set; }
        public string NewPassword { get; set; }
        public string ProfilePic { get; set; }
        public string Name { get; set; }
        public string? MobileNumber { get; set; }
        public bool IsFirstTime { get; set; }
        public string UserOfflineMusic { get; set; } = string.Empty;
    }
    public class LoginResponseWeb
    {
        public int Id { get; set; }
        public string UserId { get; set; }
        public string UserEmail { get; set; }
        public string UserRole { get; set; }
        public string ProfilePic { get; set; }
        public string Name { get; set; }
        public string? MobileNumber { get; set; }
    }
}
