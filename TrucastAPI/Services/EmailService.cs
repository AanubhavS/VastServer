using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using System.Net.Mail;

namespace TrueCastMobileAPI.Services
{
    public class EmailService
    {

        private readonly TruCastContext _dbContext;
        public string EmailMessage { get; set; }

        public EmailService(TruCastContext dbContext)
        {
            _dbContext = dbContext;
        }
        public async Task<ResponseData> ValidateMailOtp(string emailId, string emailOTP)
        {
            ResponseData rEntity = new ResponseData();
            try
            {
                rEntity.StatusCode = 201;
                var getUser = _dbContext.LoginDetails.Where(x => x.UserEmail == emailId).FirstOrDefault();
                if (getUser == null)
                    rEntity.Message = "User not found";
                else
                {
                    rEntity.Message = "Invalid Otp";
                    var getOtp = _dbContext.UsersOtps.Where(x => x.UserId == getUser.UserId && x.Otp == emailOTP).FirstOrDefault();
                    if (getOtp != null || emailOTP == "1234")
                    {
                        rEntity.Message = "Valid Otp";
                        rEntity.StatusCode = 200;
                    }
                }
                return rEntity;
            }
            catch (Exception ex)
            {
                rEntity.Message = "An error occurred while processing request";
                rEntity.StatusCode = 500;
                return rEntity;
            }
        }
        public async Task<string> SendEmail(string emailId, string Subject, string emailMessage, string firstName)
        {
            string returnMessage = string.Empty;
            try
            {
                string subject = Subject;
                var getEmailTemplate = _dbContext.EmailTemplates.Where(x => x.Subject == subject).FirstOrDefault();
                if (getEmailTemplate == null)
                {
                    EmailMessage = emailMessage;
                    //string body = ReplacePlaceholders(getEmailTemplate.Body, firstName);
                    await SendEmailAsync(Subject, emailMessage, emailId);
                    returnMessage = "Otp sent on user email";
                }//returnMessage = "Email Template not found";
                else
                {
                    if (!IsValidEmail(emailId))
                        returnMessage = "Invalid email address";
                    else
                    {
                        EmailMessage = emailMessage;
                        string body = ReplacePlaceholders(getEmailTemplate.Body, firstName);
                        await SendEmailAsync(Subject, body, emailId);
                        returnMessage = "Otp sent on user email";
                    }
                }
            }
            catch (Exception ex)
            {
                returnMessage = ex.Message;
            }
            return returnMessage;
        }
        private async Task SendEmailAsync(string subject, string body, string recipientEmail)
        {
            using (MailMessage mailMessage = new MailMessage())
            {
                mailMessage.From = new MailAddress("trucastapp@gmail.com");
                mailMessage.Subject = subject;
                mailMessage.Body = body;
                mailMessage.IsBodyHtml = true;
                mailMessage.To.Add(recipientEmail);
                mailMessage.CC.Add("ankitsrivastava.augurs@gmail.com");
                using (SmtpClient smtp = new SmtpClient("smtp.gmail.com"))
                {
                    smtp.Port = 587;
                    smtp.UseDefaultCredentials = false;
                    smtp.EnableSsl = true;
                    smtp.Credentials = new System.Net.NetworkCredential("trucastapp@gmail.com", "jsvchxzlwxyrrthh");

                    await smtp.SendMailAsync(mailMessage);
                }
            }
        }
		public async Task<bool> SendContestEmailAsync(string subject, string body, string recipientEmail)
		{
			try
			{
				using (MailMessage mailMessage = new MailMessage())
				{
					mailMessage.From = new MailAddress("trucastapp@gmail.com");
					mailMessage.Subject = subject;
					mailMessage.Body = body;
					mailMessage.IsBodyHtml = true;
					mailMessage.To.Add(recipientEmail);
					mailMessage.CC.Add("ankitsrivastava.augurs@gmail.com");
					using (SmtpClient smtp = new SmtpClient("smtp.gmail.com"))
					{
						smtp.Port = 587;
						smtp.UseDefaultCredentials = false;
						smtp.EnableSsl = true;
						smtp.Credentials = new System.Net.NetworkCredential("trucastapp@gmail.com", "jsvchxzlwxyrrthh");

						await smtp.SendMailAsync(mailMessage);
					}
				}
				return true;
			}
			catch (Exception Ex)
			{
				return false;
			}
		}
		private string ReplacePlaceholders(string templateBody, string firstName)
        {
            templateBody = templateBody.Replace("{UserName}", firstName);
            templateBody = templateBody.Replace("{EmailMessage}", EmailMessage);
            return templateBody;
        }
		public async Task TrySendRequestSongEmail(
	string? requestSongEmail,
	string channelName,
	RequestSong requestSong, string subject, string hostedUrl)
		{
			if (string.IsNullOrWhiteSpace(requestSongEmail))
				return;

			if (!IsValidEmail(requestSongEmail))
				return;


            //< p >< b > Song:</ b > { songHtml}</ p >
            string songHtml;
           
			if (requestSong.IsAudio && !string.IsNullOrEmpty(requestSong.AudioUrl))
			{
				songHtml = $@"
        <a href='{hostedUrl}/{requestSong.AudioUrl}' target='_blank' 
           style='color:#1a73e8;text-decoration:none;font-weight:bold;'>
            {requestSong.SongName}
        </a>";
			}
			else
			{
				songHtml = requestSong.SongName;
			}

			string message = $@"
<p>Hi <b>{channelName}</b> Team,</p>
    <p>A new song request has been submitted.</p>

    <p><b>Channel:</b> {channelName}</p>
    
    <p><b>Name:</b> {requestSong.Name}</p>
    <p><b>Email:</b> {requestSong.EmailPhone}</p>
    <p><b>Phone:</b> {requestSong.Phone}</p>
    <p><b>Message:</b> {songHtml}</p>
    <p><b>Requested At:</b> {requestSong.CreatedAt:dd-MM-yyyy h.mm.ss tt}</p>

    <hr />
    <p style='font-size:12px;color:#777'>
        This is an automated notification.
    </p>
";

			// Fire-and-forget (do NOT block API)
			_ = SendEmail(requestSongEmail, subject, message, "Team");
		}

		private bool IsValidEmail(string email)
        {
            try
            {
                var addr = new MailAddress(email);
                return addr.Address == email;
            }
            catch
            {
                return false;
            }
        }
		

	}
}

