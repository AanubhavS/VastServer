using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
using System.Security.Claims;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class OpenRadioNotificationController : ControllerBase
	{
		private readonly TruCastContext _dbContext;
		private readonly IConfiguration _configuration;
		private readonly ErrorResponseService _errorResponseService;
		private readonly TokenBlacklistService _tokenBlacklistService;
		private readonly FirebaseMessagingService _firebaseMessagingService;
		private readonly EmailService _emailService;
		public OpenRadioNotificationController(TruCastContext dbContext, IConfiguration configuration, ErrorResponseService errorResponseService, TokenBlacklistService tokenBlacklistService, FirebaseMessagingService firebaseMessagingService, EmailService emailService)
		{
			_dbContext = dbContext;
			_configuration = configuration;
			_errorResponseService = errorResponseService;
			_tokenBlacklistService = tokenBlacklistService;
			_firebaseMessagingService = firebaseMessagingService;
			_emailService = emailService;
		}
		[HttpPost]
		[Route("SendContestNotification")]
		public async Task<IActionResult> SendContestNotification([FromBody] ContestNotification request)
		{
			
			ResponseData rEntity = new ResponseData
			{
				Message = "Unable to acknowledge the request. Please try again.",
				StatusCode = 201
			};

			if (request == null)
			{
				return Ok(rEntity);
			}
			
			var channelDetails = await _dbContext.ChannelDetails
				.FirstOrDefaultAsync(x => x.ID == request.ChannelId);

			if (channelDetails == null)
			{
				rEntity.Message = "No channel found";
				return Ok(rEntity);
			}

			if (string.IsNullOrEmpty(channelDetails.ContestEmail))
			{
				rEntity.Message = "Unable to acknowledge the request. Please contact admin.";
				return Ok(rEntity);
			}
			string UserName = request.UserName ?? ""; 
			string UserEmail = request.UserEmail ?? "";
			string UserPhone = request.UserPhone ?? "";
			string body = $@"
<html xmlns=""http://www.w3.org/1999/xhtml"">
<head>
<title></title>
</head>
<body>
<img src=""https://trucastsolutions.com/wp-content/uploads/2019/09/trucast-logo.png"" /><br /><br />
<div style=""border-top: 3px solid #22BCE5"">&nbsp;</div>
<span style=""font-family: Arial; font-size: 10pt"">
<b>Hi Contest Owner,</b><br />
                     Please find below the customer details for the contest posted on 
<b>{channelDetails.ChannelName} : </b><br /><br/>
&nbsp; &nbsp; <bName : </b> {UserName}<br/>
&nbsp; &nbsp; <b>Email : </b> {UserEmail}<br/>
&nbsp; &nbsp; <b>Phone No : </b> {UserPhone}<br/><br/>
              These details are being shared based on the customer’s interest in participating. Kindly proceed with the next steps to engage with them.<br /><br />
                      Thank you for choosing <b>TruKast</b>.<br />
                      Best regards,<br />
<b>Team TruKast</b>
</span>
</body>
</html>";

			string subject = "Customer Details for Trucast Contest";
			bool status = await _emailService.SendContestEmailAsync(subject, body, channelDetails.ContestEmail);

			if (status)
			{
				rEntity.StatusCode = 200;
				rEntity.Message = "Your request has been acknowledged.";
			}
			else
			{
				rEntity.Message = "There's a problem in acknowledging the request. Please try again.";
			}

			return Ok(rEntity);
		}
	}
}
