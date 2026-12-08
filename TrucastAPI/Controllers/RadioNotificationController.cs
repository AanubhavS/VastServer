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
	public class RadioNotificationController : ControllerBase
	{
		private readonly TruCastContext _dbContext;
		private readonly IConfiguration _configuration;
		private readonly ErrorResponseService _errorResponseService;
		private readonly TokenBlacklistService _tokenBlacklistService;
		private readonly FirebaseMessagingService _firebaseMessagingService;
		private readonly EmailService _emailService;
		public RadioNotificationController(TruCastContext dbContext, IConfiguration configuration, ErrorResponseService errorResponseService, TokenBlacklistService tokenBlacklistService, FirebaseMessagingService firebaseMessagingService, EmailService emailService)
		{
			_dbContext = dbContext;
			_configuration = configuration;
			_errorResponseService = errorResponseService;
			_tokenBlacklistService = tokenBlacklistService;
			_firebaseMessagingService = firebaseMessagingService;
			_emailService = emailService;
		}

		[HttpPost("NotificationOnOFF")]
		public async Task<IActionResult> NotificationOnOFF(NotificationRequest request)
		{
			try
			{
				ResponseData responseData = new ResponseData();
				responseData.StatusCode = 201;
				responseData.Message = "User not found";
				// Extract the UserID from the JWT token claims
				var userIdClaim = User.FindFirst(ClaimTypes.Name);

				if (userIdClaim == null)
				{
					responseData.StatusCode = 401;
					responseData.Message = "User not authenticated";
					return StatusCode(responseData.StatusCode, responseData);
				}

				string userId = userIdClaim.Value; // Get the UserID from claims

				// Check if the account is deactivated
				var isUserDeactivated = await _dbContext.UserDetails
					.Where(ud => ud.UserId == userId)
					.Select(ud => ud.IsActive)
					.FirstOrDefaultAsync();

				if (isUserDeactivated == false) // Account is deactivated
				{
					responseData.StatusCode = 400;
					responseData.Message = "Account is deactivated";
					return StatusCode(responseData.StatusCode, responseData);
				}

				if (request.IsNotification == null)
				{
					responseData.StatusCode = 400;
					responseData.Message = "IsNotification is required";
					return StatusCode(responseData.StatusCode, responseData);

				}

				if (string.IsNullOrWhiteSpace(request.FcmDeviceToken))
				{
					responseData.StatusCode = 400;
					responseData.Message = "FcmDeviceToken is required";
					return StatusCode(responseData.StatusCode, responseData);
				}

				if (string.IsNullOrWhiteSpace(request.DeviceType))
				{
					responseData.StatusCode = 400;
					responseData.Message = "Device Type should be ios or android";
					return StatusCode(responseData.StatusCode, responseData);
				}

				request.DeviceType = request.DeviceType.ToLowerInvariant();

				// Check if UserID exists in UserDeviceTokens
				var userDeviceTokens = await _dbContext.UserDeviceTokens
					.Where(udt => udt.UserID == userId && udt.IsActive == true)
					.ToListAsync();

				// Check if FcmDeviceToken exists in UserDeviceTokens
				var existingDeviceToken = await _dbContext.UserDeviceTokens
					.FirstOrDefaultAsync(udt => udt.FcmDeviceToken == request.FcmDeviceToken && udt.IsActive == true);

				string responseMessage;

				if (existingDeviceToken != null && existingDeviceToken.UserID != userId)
				{
					// Case 4: The same FcmDeviceToken is associated with a different UserID
					// Check if the FcmDeviceToken is associated with the current UserID
					var currentUserTokens = _dbContext.UserDeviceTokens
						.Where(udt => udt.UserID == userId && udt.FcmDeviceToken == request.FcmDeviceToken && udt.IsActive == true)
						.ToList();

					if (currentUserTokens.Any())
					{
						// Step 1: Update the IsNotification value for the current user's FcmDeviceToken
						foreach (var token in currentUserTokens)
						{
							token.IsNotification = request.IsNotification.Value;
							token.CreatedOn = DateTime.Now;
						}

						var allCurrentUsers = _dbContext.UserDeviceTokens
														.Where(udt => udt.UserID == userId && udt.IsActive == true)
														.ToList();
						if (allCurrentUsers.Any())
						{
							foreach (var users in allCurrentUsers)
							{
								users.IsNotification = request.IsNotification.Value;
								users.CreatedOn = DateTime.Now;
							}
						}
						await _dbContext.SaveChangesAsync();
					}
					else
					{
						// Step 2: Create a new record for the current UserID with the provided FcmDeviceToken
						var newDeviceToken = new UserDeviceTokens
						{
							UserID = userId,
							FcmDeviceToken = request.FcmDeviceToken,
							DeviceType = request.DeviceType,
							IsActive = true,
							IsNotification = request.IsNotification.Value,
							CreatedOn = DateTime.Now
						};

						_dbContext.UserDeviceTokens.Add(newDeviceToken);
						await _dbContext.SaveChangesAsync();

						// Step 3: Update IsNotification for all tokens associated with the current userId
						var allTokensForCurrentUser = _dbContext.UserDeviceTokens
							.Where(udt => udt.UserID == userId & udt.IsActive == true)
							.ToList();

						foreach (var token in allTokensForCurrentUser)
						{
							token.IsNotification = request.IsNotification.Value;
							token.CreatedOn = DateTime.Now; // Update the timestamp
						}

						await _dbContext.SaveChangesAsync();
					}

					// Set the response message based on the `IsNotification` value
					responseMessage = request.IsNotification.Value
						? "Notification is on successfully"
						: "Notification is off successfully";
				}


				else if (!userDeviceTokens.Any() && existingDeviceToken == null)
				{
					// Case 1: UserID is not available && FcmDeviceToken is not available
					var newDeviceToken = new UserDeviceTokens
					{
						UserID = userId,
						FcmDeviceToken = request.FcmDeviceToken,
						DeviceType = request.DeviceType,
						IsActive = true,
						IsNotification = request.IsNotification.Value,
						CreatedOn = DateTime.Now
					};

					_dbContext.UserDeviceTokens.Add(newDeviceToken);
					await _dbContext.SaveChangesAsync();

					responseMessage = "Notification is on successfully";
				}
				else if (userDeviceTokens.Any() && existingDeviceToken == null)
				{
					// Case 2: UserID is available && FcmDeviceToken is not available
					var previousIsNotification = userDeviceTokens.FirstOrDefault()?.IsNotification ?? request.IsNotification.Value;

					var newDeviceToken = new UserDeviceTokens
					{
						UserID = userId,
						FcmDeviceToken = request.FcmDeviceToken,
						DeviceType = request.DeviceType,
						IsActive = true,
						IsNotification = previousIsNotification,
						CreatedOn = DateTime.Now
					};

					_dbContext.UserDeviceTokens.Add(newDeviceToken);

					//foreach (var token in userDeviceTokens)
					//{
					//    token.IsNotification = request.IsNotification.Value;
					//}

					await _dbContext.SaveChangesAsync();

					responseMessage = previousIsNotification
						? "Notification is on successfully"
						: "Notification is off successfully";
				}
				else if (userDeviceTokens.Any() && existingDeviceToken != null)
				{
					// Case 3: UserID is available && FcmDeviceToken is available
					foreach (var token in userDeviceTokens)
					{
						token.IsNotification = request.IsNotification.Value;
						token.CreatedOn = DateTime.Now; // Update the CreatedOn for consistency
					}

					await _dbContext.SaveChangesAsync();

					responseMessage = request.IsNotification.Value
						? "Notification is on successfully"
						: "Notification is off successfully";
				}
				else
				{
					responseMessage = "No action was required.";
				}

				// Return a success response in the desired format
				responseData.StatusCode = 200;
				responseData.Message = responseMessage;
				responseData.Details = request;
				return StatusCode(responseData.StatusCode, responseData);
			}
			catch (Exception ex)
			{
				return StatusCode(500, ex.Message);
			}
		}

		[HttpPost("GetNotificationDetails")]
		public async Task<IActionResult> GetNotificationDetails()
		{
			try
			{
				ResponseData responseData = new ResponseData();
				responseData.StatusCode = 201;
				responseData.Message = "User not found";
				// Extract the UserID from the JWT token claims
				var userIdClaim = User.FindFirst(ClaimTypes.Name);

				if (userIdClaim == null)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Unauthorized access";
					return StatusCode(responseData.StatusCode, responseData);
				}

				string userId = userIdClaim.Value; // Get the UserID from claims

				// Check if the account is deactivated
				var isUserDeactivated = await _dbContext.UserDetails
					.Where(ud => ud.UserId == userId)
					.Select(ud => ud.IsActive)
					.FirstOrDefaultAsync();

				if (isUserDeactivated == false) // Account is deactivated
				{
					responseData.StatusCode = 400;
					responseData.Message = "Account is deactivated";
					return StatusCode(responseData.StatusCode, responseData);

				}

				// Fetch user's sign-up date
				var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);
				if (user == null)
				{
					responseData.StatusCode = 404;
					responseData.Message = "User not found";
					return StatusCode(responseData.StatusCode, responseData);

				}

				DateTime userSignupDate = user.CreatedOn;
				var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

				// Fetch notifications since the user's sign-up date
				var notifications = await _dbContext.NotificationDetails
	.Where(n => n.IsActive && n.CreatedAt >= userSignupDate)
	.OrderByDescending(n => n.CreatedAt)
	.Select(n => new
	{
		n.ID,
		n.Title,
		n.Message,
		n.CreatedAt,
		ImageUrl = string.IsNullOrEmpty(n.Images) ? baseUrl + "/Documents/Users/Images/DefaultChannel.png" + n.Images : baseUrl + "/" + n.Images,
		n.IsActive
	})
	.ToListAsync();
				// Check if notifications exist
				if (notifications == null || !notifications.Any())
				{
					responseData.StatusCode = 404;
					responseData.Message = "No Notification found";
					return StatusCode(responseData.StatusCode, responseData);
				}

				// Format CreatedAt to dd/MM/yyyy
				var formattedNotifications = notifications.Select(n => new
				{
					n.ID,
					n.Title,
					NotificationMessage = n.Message,
					Date = n.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
					Time = n.CreatedAt.ToString("hh:mm tt"),    // Format Time as hh:mm tt (12-hour format with AM/PM)
					n.IsActive,
					n.ImageUrl
				});
				responseData.StatusCode = 200;
				responseData.Message = "Notifications retrieved successfully";
				responseData.Details = formattedNotifications;
				return StatusCode(responseData.StatusCode, responseData);
			}
			catch (Exception Ex)
			{
				return StatusCode(500, Ex.Message);
			}
		}

		[HttpPost("GetNotificationWithPagination")]
		public async Task<IActionResult> GetNotificationWithPagination(int page, int pageSize)
		{
			try
			{
				ResponseData responseData = new ResponseData();
				responseData.StatusCode = 201;
				responseData.Message = "User not found";
				var userIdClaim = User.FindFirst(ClaimTypes.Name);

				if (userIdClaim == null)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Unauthorized access";
					return StatusCode(responseData.StatusCode, responseData);
				}

				string userId = userIdClaim.Value; // Get the UserID from claims

				// Check if the account is deactivated
				var isUserDeactivated = await _dbContext.UserDetails
					.Where(ud => ud.UserId == userId)
					.Select(ud => ud.IsActive)
					.FirstOrDefaultAsync();

				if (isUserDeactivated == false) // Account is deactivated
				{
					responseData.StatusCode = 400;
					responseData.Message = "Account is deactivated";
					return StatusCode(responseData.StatusCode, responseData);
				}

				// Fetch user's sign-up date
				var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);
				if (user == null)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(404, "User not found");
					return BadRequest(errorResponse);
				}

				DateTime userSignupDate = user.CreatedOn;

				// Fetch notifications since the user's sign-up date
				var totalNotifications = await _dbContext.NotificationDetails
					.Where(n => n.IsActive && n.CreatedAt >= userSignupDate)
					.CountAsync();

				if (totalNotifications == 0)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(404, "No Notification found");
					return BadRequest(errorResponse);
				}

				// Calculate pagination
				var notifications = await _dbContext.NotificationDetails
					.Where(n => n.IsActive && n.CreatedAt >= userSignupDate)
					.OrderByDescending(n => n.CreatedAt) // Sort by most recent
					.Skip((page - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();
				var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
				var formattedNotifications = notifications.Select(n => new
				{
					n.ID,
					n.Title,
					NotificationMessage = n.Message,
					Date = n.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
					Time = n.CreatedAt.ToString("hh:mm tt"),    // Format Time as hh:mm tt (12-hour format with AM/PM)
					n.IsActive,
					ImageUrl = string.IsNullOrEmpty(n.Images) ? baseUrl + "/Documents/Users/Images/DefaultChannel.png" + n.Images : baseUrl + "/" + n.Images
				});
				responseData.StatusCode = 200;
				responseData.Message = "Notifications retrieved successfully";
				responseData.Details = formattedNotifications;
				return StatusCode(responseData.StatusCode, responseData);

			}
			catch (Exception Ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
				return StatusCode(500, Ex.Message);
			}
		}

		[HttpPost("NotificationCount")]
		public async Task<IActionResult> NotificationCount()
		{
			ResponseData responseData = new ResponseData();
			responseData.StatusCode = 201;
			responseData.Message = "User not found";
			try
			{
				var userIdClaim = User.FindFirst(ClaimTypes.Name);

				if (userIdClaim == null)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Unauthorized access";
					return StatusCode(responseData.StatusCode, responseData);
				}

				string userId = userIdClaim.Value;

				var isUserDeactivated = await _dbContext.UserDetails
														.Where(u => u.UserId == userId)
														.Select(u => u.IsActive)
														.FirstOrDefaultAsync();

				if (isUserDeactivated == false)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Account is deactivated";
					return StatusCode(responseData.StatusCode, responseData);

				}

				// Fetch user's sign-up date
				var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);

				if (user == null)
				{
					responseData.StatusCode = 404;
					responseData.Message = "User not found";
					return StatusCode(responseData.StatusCode, responseData);
				}

				DateTime userSignupDate = user.CreatedOn;

				int notifications = await _dbContext.NotificationDetails
													.Where(n => n.IsActive == true && n.CreatedAt >= userSignupDate)
													.CountAsync();
				responseData.StatusCode = 200;
				responseData.Message = "Notification count retrieved successfully";
				responseData.Details = notifications;
				return StatusCode(responseData.StatusCode, responseData);
			}

			catch (Exception Ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
				return StatusCode(500, Ex.Message);
			}

		}
		[HttpPost("GetNotificationStatus")]
		public async Task<IActionResult> GetNotificationStatus(NotificationRequest request)
		{
			ResponseData responseData = new ResponseData();
			responseData.StatusCode = 201;
			responseData.Message = "User not found";
			try
			{
				var userIdClaim = User.FindFirst(ClaimTypes.Name);

				if (userIdClaim == null)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Unauthorized access";
					return StatusCode(responseData.StatusCode, responseData);
				}

				string userId = userIdClaim.Value;

				var isUserDeactivated = await _dbContext.UserDetails
														.Where(u => u.UserId == userId)
														.Select(u => u.IsActive)
														.FirstOrDefaultAsync();

				if (isUserDeactivated == false)
				{
					responseData.StatusCode = 400;
					responseData.Message = "Account is deactivated";
					return StatusCode(responseData.StatusCode, responseData);

				}

				// Fetch user's sign-up date
				var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);

				if (user == null)
				{
					responseData.StatusCode = 404;
					responseData.Message = "User not found";
					return StatusCode(responseData.StatusCode, responseData);
				}

				DateTime userSignupDate = user.CreatedOn;

				var existingDeviceToken = await _dbContext.UserDeviceTokens
					.FirstOrDefaultAsync(udt => udt.FcmDeviceToken == request.FcmDeviceToken && udt.IsActive == true && udt.UserID == userId);
				bool status = false;

				if (existingDeviceToken != null)
				{
					status = existingDeviceToken.IsNotification;
				}
				else
				{
					status = false;
				}
				responseData.StatusCode = 200;
				responseData.Message = "Notification status retrieved successfully";
				responseData.Details = status;
				return StatusCode(responseData.StatusCode, responseData);
			}

			catch (Exception Ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
				return StatusCode(500, Ex.Message);
			}

		}
		[HttpPost]
		[Route("SendContestNotification")]
		public async Task<IActionResult> SendContestNotification([FromBody] ContestNotification request)
		{
			string UserId = User.FindFirst(ClaimTypes.Name)?.Value;

			UserDetail userDetails = await _dbContext.UserDetails.FirstOrDefaultAsync(x => x.UserId == UserId);
			ResponseData rEntity = new ResponseData
			{
				Message = "Unable to acknowledge the request. Please try again.",
				StatusCode = 201
			};

			if (request == null)
			{
				return Ok(rEntity);
			}
			if(userDetails == null)
			{
				rEntity.Message = "User not found";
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
			string UserName = userDetails.FirstName ?? ""; 
			string UserEmail = userDetails.UserEmail ?? "";
			string UserPhone = userDetails.PhoneNumber ?? "";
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
