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
    //creted by tufail
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class NotificationController : ControllerBase
    {
        private readonly TruCastContext _dbContext;
        private readonly IConfiguration _configuration;
        private readonly ErrorResponseService _errorResponseService;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly FirebaseMessagingService _firebaseMessagingService;

        public NotificationController(TruCastContext dbContext, IConfiguration configuration, ErrorResponseService errorResponseService, TokenBlacklistService tokenBlacklistService, FirebaseMessagingService firebaseMessagingService)
        {
            _dbContext = dbContext;
            _configuration = configuration;
            _errorResponseService = errorResponseService;
            _tokenBlacklistService = tokenBlacklistService;
            _firebaseMessagingService = firebaseMessagingService;
        }

        [HttpPost("NotificationOnOFF")]
        public async Task<IActionResult> NotificationOnOFF(NotificationRequest request)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(401, "User not authenticated");
                    return BadRequest(errorResponse);
                }

                string userId = userIdClaim.Value; // Get the UserID from claims

                // Check if the account is deactivated
                var isUserDeactivated = await _dbContext.UserDetails
                    .Where(ud => ud.UserId == userId)
                    .Select(ud => ud.IsActive)
                    .FirstOrDefaultAsync();

                if (isUserDeactivated == false) // Account is deactivated
                {
                    var deactivateResponse = new DeactivatedAccount
                    {
                        Status = 400,
                        Message = "Account is deactivated"
                    };

                    return BadRequest(deactivateResponse);
                }

                if (request.IsNotification == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "IsNotification is required");
                    return BadRequest(errorResponse);
                }

                if (string.IsNullOrWhiteSpace(request.FcmDeviceToken))
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "FcmDeviceToken is required");
                    return BadRequest(errorResponse);
                }

                if (string.IsNullOrWhiteSpace(request.DeviceType))
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Device Type should be ios or android");
                    return BadRequest(errorResponse);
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
                var successResponse = new
                {
                    Status = 200,
                    Message = responseMessage,
                    Details = request
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpPost("GetNotificationDetails")]
        public async Task<IActionResult> GetNotificationDetails()
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Unauthorized access");
                    return BadRequest(errorResponse);
                }

                string userId = userIdClaim.Value; // Get the UserID from claims

                // Check if the account is deactivated
                var isUserDeactivated = await _dbContext.UserDetails
                    .Where(ud => ud.UserId == userId)
                    .Select(ud => ud.IsActive)
                    .FirstOrDefaultAsync();

                if (isUserDeactivated == false) // Account is deactivated
                {
                    var deactivateResponse = new DeactivatedAccount
                    {
                        Status = 400,
                        Message = "Account is deactivated"
                    };

                    return BadRequest(deactivateResponse);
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
                var notifications = await _dbContext.NotificationDetails
                                                     .Where(n => n.IsActive && n.CreatedAt >= userSignupDate)
                                                     .OrderByDescending(n => n.CreatedAt) // Sort by most recent
                                                     .ToListAsync();

                // Check if notifications exist
                if (notifications == null || !notifications.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No Notification found");
                    return BadRequest(errorResponse);
                }

                // Format CreatedAt to dd/MM/yyyy
                var formattedNotifications = notifications.Select(n => new
                {
                    n.ID,
                    n.Title,
                    NotificationMessage = n.Message,
                    Date = n.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Time = n.CreatedAt.ToString("hh:mm tt"),    // Format Time as hh:mm tt (12-hour format with AM/PM)
                    n.IsActive
                });

                // Prepare the response
                var response = new
                {
                    Status = 200,
                    Message = "Notifications retrieved successfully",
                    Details = formattedNotifications
                };

                return Ok(response);
            }
            catch (Exception)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
                return BadRequest(errorResponse);
            }
        }

        [HttpPost("GetNotificationWithPagination")]
        public async Task<IActionResult> GetNotificationWithPagination(int page, int pageSize)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Unauthorized access");
                    return BadRequest(errorResponse);
                }

                string userId = userIdClaim.Value; // Get the UserID from claims

                // Check if the account is deactivated
                var isUserDeactivated = await _dbContext.UserDetails
                    .Where(ud => ud.UserId == userId)
                    .Select(ud => ud.IsActive)
                    .FirstOrDefaultAsync();

                if (isUserDeactivated == false) // Account is deactivated
                {
                    var deactivateResponse = new DeactivatedAccount
                    {
                        Status = 400,
                        Message = "Account is deactivated"
                    };

                    return BadRequest(deactivateResponse);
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

                var formattedNotifications = notifications.Select(n => new
                {
                    n.ID,
                    n.Title,
                    NotificationMessage = n.Message,
                    Date = n.CreatedAt.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
                    Time = n.CreatedAt.ToString("hh:mm tt"),    // Format Time as hh:mm tt (12-hour format with AM/PM)
                    n.IsActive
                });

                // Prepare the response
                var response = new
                {
                    Status = 200,
                    Message = "Notifications retrieved successfully",
                    //TotalCount = totalNotifications,
                    //Page = page,
                    //PageSize = pageSize,
                    Details = formattedNotifications
                };

                return Ok(response);
            }
            catch (Exception)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
                return BadRequest(errorResponse);
            }
        }

        [HttpPost("NotificationCount")]
        public async Task<IActionResult> NotificationCount()
        {

            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Unauthorized access");
                    return BadRequest(errorResponse);
                }

                string userId = userIdClaim.Value;

                var isUserDeactivated = await _dbContext.UserDetails
                                                        .Where(u => u.UserId == userId)
                                                        .Select(u => u.IsActive)
                                                        .FirstOrDefaultAsync();

                if (isUserDeactivated == false)
                {
                    var deactivateResponse = new DeactivatedAccount
                    {
                        Status = 400,
                        Message = "Account is deactivated"
                    };
                }

                // Fetch user's sign-up date
                var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "User not found");
                    return BadRequest(errorResponse);
                }

                DateTime userSignupDate = user.CreatedOn;

                int notifications = await _dbContext.NotificationDetails
                                                    .Where(n => n.IsActive == true && n.CreatedAt >= userSignupDate)
                                                    .CountAsync();
                var response = new
                {
                    Status = 200,
                    Message = "Notification count retrieved successfully",
                    Details = notifications
                };

                return Ok(response);
            }

            catch (Exception)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error");
                return BadRequest(errorResponse);
            }

        }

    }
}
