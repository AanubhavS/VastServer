using System.ComponentModel.DataAnnotations;

namespace TrueCastMobileAPI.Model
{
    public class UserDetailsModel
    {
        public string FirstName { get; set; }
        public string UserId { get; set; }
        public string MiddleName { get; set; }

        public string UserRole { get; set; }

        public DateTime? DOB { get; set; }

        public string EmailAddress { get; set; }

        public string PhoneNumber { get; set; }

        public string Address { get; set; }

        public string City { get; set; }

        public string State { get; set; }

        public string ZipCode { get; set; }
    }
    public class UserUpdateModel
    {
        public string? Name { get; set; }
        public string? EmailAddress { get; set; }

        public string? PhoneNumber { get; set; }

        public string? Address { get; set; }

        public IFormFile? profilePic { get; set; }
        public IFormFile? UserPic { get; set; }

    }
    public class UserViewModel
    {
        public string? Name { get; set; }
        public string? EmailAddress { get; set; }
        public string? PhoneNumber { get; set; }
        public string? Address { get; set; }
        public string? ProfilePicPath { get; set; } // return URL or path to the image
    }

    public class UploadDoc
    {
        public IFormFile? Licence { get; set; }
        public IFormFile? Insurance { get; set; }
        public IFormFile? Doc { get; set; }
    }
    public class NewUserModel
    {
        public string? Name { get; set; }
        public string? PhoneNumber { get; set; }

        public string? UserRole { get; set; }
        public string? UseProfile { get; set; }
        public string? EmailAddress { get; set; }

        public string? Password { get; set; }
        public string? Address { get; set; }
    }
    public class NewUserModelStream
    {
        public string? Name { get; set; }
        public string? PhoneNumber { get; set; }

        public string? UserRole { get; set; }
        public string? UseProfile { get; set; }
        public IFormFile UserPic { get; set; }
        public string? EmailAddress { get; set; }

        public string? Password { get; set; }
        public string? Address { get; set; }
    }
    public class NewRadioUserModel
	{
		[Required(ErrorMessage = "Name is required.")]
		public string Name { get; set; }

		[Required(ErrorMessage = "Email address is required.")]
		[EmailAddress(ErrorMessage = "Invalid email address format.")]
		public string EmailAddress { get; set; }

		[Required(ErrorMessage = "Password is required.")]
		[MinLength(6, ErrorMessage = "Password must be at least 6 characters long.")]
		public string Password { get; set; }
		public string? UserRole { get; set; }
	}
	public class LoginRequest
    {
        public string UserId { get; set; }
        public string Password { get; set; }
        public string UserRole { get; set; }
        public string? FcmDeviceToken { get; set; }

    }
    public class LoginRequestRadio
    {
        public string UserId { get; set; }
        public string Password { get; set; }
        public string UserRole { get; set; }
        public string? FcmDeviceToken { get; set; }
        public string? DeviceType { get; set; }

    }
    public class DashboardRequestRadio
    {

        public string? FcmDeviceToken { get; set; }
        public string? DeviceType { get; set; }

    }
    public class DashboardRequestRadioV1
    {
        public string GroupName { get; set; } = null!;
        public string? FcmDeviceToken { get; set; }
        public string? DeviceType { get; set; }

    }
    public class ForgotPasswordRequest
    {
        public string UserEmail { get; set; }
    }
    public class VerifyOtpRequest
    {
        public string? UserId { get; set; }
        public string OTP { get; set; }
        public string? Type { get; set; }
    }
    public class ResendOtpRequest
    {
        public string UserId { get; set; }
        public string? Type { get; set; }
    }
    public class ChangePasswordRequest
    {
        public string? UserId { get; set; }
        public string? CurrentPassword { get; set; }
        public string NewPassword { get; set; }
        public string? Type { get; set; } // e.g., "forgot" or "change"
    }
    public class UserDetailRequestDto
    {
        public string? UserId { get; set; }
        public bool IsActive { get; set; }
    }

    public class ContentViewModel
    {
        public string? PrivacyURL { get; set; }
        public string? AboutURL { get; set; }
        public string? TermURL { get; set; }
        public bool IsNotification { get; set; }
        public bool IsFirstTime { get; set; }
    }
    public class UserDetailDto
    {
        public int Id { get; set; }
        public string UserId { get; set; } = "";
        public string FirstName { get; set; } = "";
        public string UserEmail { get; set; } = "";
        public string PhoneNumber { get; set; } = "";
        public string Address { get; set; } = "";
        public int UserRole { get; set; }
        public string CreatedOn { get; set; } = "";
        public string CreatedBy { get; set; } = "";
        public string ProfilePic { get; set; } = "";
        public bool IsActive { get; set; }
        public bool IsNotification { get; set; } = false;
    }

}
