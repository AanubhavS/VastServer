using FirebaseAdmin.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json.Linq;
using System.Security.Claims;
using System.Text.RegularExpressions;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class UserController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        private readonly ErrorResponseService _errorResponseService;
        private readonly GeneralService _generalService;
        public UserController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, ErrorResponseService errorResponseService, GeneralService generalService)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
            _errorResponseService = errorResponseService;
            _generalService = generalService;
        }
		[Authorize]
		[HttpPost]
		[Route("GetUserDetails")]
		public async Task<IActionResult> GetUserDetails()
		{
			string UserId = User.FindFirst(ClaimTypes.Name)?.Value;
			string UserType = User.FindFirst(ClaimTypes.Role)?.Value;
			ResponseData1 rEntity = new ResponseData1();
			rEntity.Message = "User details not found";
			rEntity.StatusCode = 201;
			try
			{
				if (!string.IsNullOrEmpty(UserType))
				{
					rEntity.Message = "Invalid role";
					int id = _generalService.GetRoleID(UserType);
					if (id != 0)
					{
						string scheme = HttpContext.Request.Scheme; // Use HttpContext if available
						string host = HttpContext.Request.Host.Value; // Use HttpContext if available
						string hostedUrl = $"{scheme}://{host}";
						string imageUrl = $"{hostedUrl}/Documents/Users/Images/avatar-default.jpg";

						UserDetail model = new UserDetail();
						model.ProfilePic = "avatar-default.jpg";
						model.FirstName = "Admin";
						rEntity.StatusCode = 200;

						var getUserDetails = await _dbContext.UserDetails
							.Where(x => (x.UserId == UserId || x.UserEmail == UserId) && x.UserRole == id && x.IsActive)
							.FirstOrDefaultAsync();

						if (getUserDetails != null)
						{
                            rEntity.Message = "User details fetched successfully";
                            if (getUserDetails.ProfilePic == null)
							{
								model.ProfilePic = null;
								getUserDetails.ProfilePic = model.ProfilePic;
							}
							else
							{
								model.ProfilePic = $"{hostedUrl}/Documents/Users/Images/" + getUserDetails.ProfilePic;
								getUserDetails.ProfilePic = model.ProfilePic;
							}

                            // Fetch the IsNotification status for the most recent token
                            //var isNotification = await _dbContext.UserDeviceTokens
                            //									 .Where(udt => udt.UserID == UserId && udt.IsActive)
                            //									 .OrderByDescending(udt => udt.CreatedOn) // Sort by creation date
                            //									 .Select(udt => udt.IsNotification)
                            //									 .FirstOrDefaultAsync();

                            //// Add IsNotification to the response
                            //getUserDetails.IsNotification = isNotification;
                            var dto = new UserDetailDto
                            {
                                Id = getUserDetails.Id,
                                UserId = getUserDetails.UserId ?? "",
                                FirstName = getUserDetails.FirstName ?? "",
                                UserEmail = getUserDetails.UserEmail ?? "",
                                PhoneNumber = getUserDetails.PhoneNumber ?? "",
                                Address = getUserDetails.Address ?? "",
                                UserRole = getUserDetails.UserRole,
                                CreatedOn = getUserDetails.CreatedOn.ToString("yyyy-MM-dd HH:mm:ss"),
                                CreatedBy = getUserDetails.CreatedBy ?? "",
                                ProfilePic = getUserDetails.ProfilePic,
                                IsActive = getUserDetails.IsActive,
                                IsNotification = getUserDetails.IsNotification ?? false
                            };

                            rEntity.StatusCode = 200;
                            rEntity.Details = dto;
                   	}
						else
							rEntity.Details = model;
					}
				}

				return Ok(rEntity);
			}
			catch
			{
				rEntity.Message = "An error occurred while processing request";
				rEntity.StatusCode = 500;
				return Ok(rEntity);
			}
		}

        [Authorize]
        [HttpPost]
        [Route("UpdateUserProfile")]
        public async Task<IActionResult> UpdateUserProfile([FromForm] UserUpdateModel model)
        {
            string UserId = User.FindFirst(ClaimTypes.Name)?.Value;
            string UserRole = User.FindFirst(ClaimTypes.Role)?.Value;
            ResponseData rEntity = new ResponseData();
            int roleId = _generalService.GetRoleID(UserRole);
            // Check if the account is deactivated
            rEntity.StatusCode = 201;
            rEntity.Message = "Role not found";
            if (roleId != 0)
            {
                var isUserDeactivated = await _dbContext.UserDetails
                        .Where(ud => ud.UserId == UserId && ud.UserRole == roleId)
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

                try
                {
                    string scheme = HttpContext.Request.Scheme; // Use HttpContext if available
                    string host = HttpContext.Request.Host.Value; // Use HttpContext if available
                    string hostedUrl = $"{scheme}://{host}";
                    string imageUrl = $"{hostedUrl}/Documents/Users/Images/avatar-default.jpg";
                    string IMRole = "";
                    rEntity.StatusCode = 201;
                    rEntity.Message = "User details not found";
                    var getUser = await _dbContext.UserDetails.Where(x => x.UserId == UserId && x.UserRole == roleId).FirstOrDefaultAsync();
                    if (string.IsNullOrEmpty(model.Name))
                    {
                        rEntity.Message = "Enter Name";
                        rEntity.StatusCode = 400;
                        return Ok(rEntity);
                    }
                    if (string.IsNullOrEmpty(model.EmailAddress))
                    {
                        rEntity.Message = "Enter Email";
                        rEntity.StatusCode = 400;
                        return Ok(rEntity);
                    }
                    else if (!Regex.IsMatch(model.EmailAddress, "^[a-zA-Z0-9._%+-]+@[a-zA-Z0-9.-]+\\.[a-zA-Z]{2,}$"))
                    {
                        rEntity.Message = "Enter Valid Email";
                        rEntity.StatusCode = 400; // Bad Request
                        return Ok(rEntity);
                    }

                    if (getUser != null)
                    {
                        var getUserLogin = await _dbContext.LoginDetails.Where(x => x.UserId == getUser.UserId && x.UserRole == roleId).FirstOrDefaultAsync();
                        if (getUserLogin != null)
                        {
                            getUserLogin.UserEmail = model.EmailAddress;
                            _dbContext.Entry(getUserLogin).State = EntityState.Modified;
                            await _dbContext.SaveChangesAsync();
                        }
                        else
                        {
                            rEntity.StatusCode = 201;
                            return Ok(rEntity);
                        }
                        if (model.profilePic != null && model.profilePic.Length != 0)
                        {
                            var fileName = model.profilePic.FileName;
                            var exFileName = getUser.ProfilePic;
                            var extension = Path.GetExtension(fileName);
                            if (!Directory.Exists(_hostEnvironment.WebRootPath + "/Documents/Users/Images"))
                            {
                                Directory.CreateDirectory(_hostEnvironment.WebRootPath + "/Documents/Users/Images");
                            }
                            var SvefileName = getUser.Id + "_" + DateTime.Now.ToString("ddMMyyyyhhmmssff");
                            var filePath = _hostEnvironment.WebRootPath + "/Documents/Users/Images/" + SvefileName + extension;
                            using (var stream = new FileStream(filePath, FileMode.Create))
                            {
                                await model.profilePic.CopyToAsync(stream);
                            }
                            getUser.ProfilePic = SvefileName + extension;
                            if (System.IO.File.Exists(_hostEnvironment.WebRootPath + "/Documents/Users/Images/" + exFileName))
                                System.IO.File.Delete(_hostEnvironment.WebRootPath + "/Documents/Users/Images/" + exFileName);
                        }

                        getUser.FirstName = model.Name;
                        getUser.UserEmail = model.EmailAddress;
                        getUser.PhoneNumber = model.PhoneNumber;
                        getUser.Address = model.Address;
                        var getUser1 = await _dbContext.UserDetails.Where(x => x.UserId == UserId && x.UserRole == roleId).FirstOrDefaultAsync();
                        getUser1.FirstName = model.Name;
                        getUser1.UserEmail = model.EmailAddress;
                        getUser1.PhoneNumber = model.PhoneNumber;
                        getUser1.Address = model.Address;
                        getUser1.ProfilePic = getUser.ProfilePic;
                        _dbContext.Update(getUser1);
                        await _dbContext.SaveChangesAsync();
                        if (getUser1.ProfilePic == null)
                        {
                            getUser1.ProfilePic = imageUrl;
                        }
                        else
                        {
                            getUser1.ProfilePic = $"{hostedUrl}/Documents/Users/Images/" + getUser1.ProfilePic;
                        }

                        var dto = new UserDetailDto
                        {
                            Id = getUser1.Id,
                            UserId = getUser1.UserId ?? "",
                            FirstName = getUser1.FirstName ?? "",
                            UserEmail = getUser1.UserEmail ?? "",
                            PhoneNumber = getUser1.PhoneNumber ?? "",
                            Address = getUser1.Address ?? "",
                            UserRole = getUser1.UserRole,
                            CreatedOn = getUser1.CreatedOn.ToString("yyyy-MM-dd HH:mm:ss"),
                            CreatedBy = getUser1.CreatedBy ?? "",
                            ProfilePic = getUser1.ProfilePic,
                            IsActive = getUser1.IsActive,
                            IsNotification = getUser1.IsNotification ?? false
                        };
                        rEntity.Details = dto;
                        rEntity.StatusCode = 200;
                        rEntity.Message = "Profile Updated";
                    }


                    return Ok(rEntity);
                }
                catch (Exception ex)
                {
                    rEntity.Message = ex.Message;
                    rEntity.StatusCode = 500;
                    return Ok(rEntity);
                }

            }
            return Ok(rEntity);
        }
        [Authorize]
        [HttpPost]
        [Route("ChangeUserPassword")]
        public async Task<IActionResult> ChangeUserPassword([FromBody] ChangePasswordRequest request)
        {
            string UserId = User.FindFirst(ClaimTypes.Name)?.Value;
            ResponseData rEntity = new ResponseData();

            // Check if the account is deactivated
            var isUserDeactivated = await _dbContext.UserDetails
                .Where(ud => ud.UserId == UserId)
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

            if (string.IsNullOrEmpty(request.NewPassword))
            {
                rEntity.Message = "Enter new password";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }

            if (request.NewPassword.Length < 8)
            {
                rEntity.Message = "Password must be at least 8 characters";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }

            if (!string.IsNullOrEmpty(request.CurrentPassword) && request.NewPassword == request.CurrentPassword)
            {
                rEntity.Message = "New password and current password cannot be the same";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }

            try
            {
                string sql;
                List<SqlParameter> parms;

                if (request.Type == "forgot")
                {
                    sql = @"EXEC [dbo].ChangePasswordForgot @UserId, @NewPassword, @Response = @Response OUTPUT";
                    parms = new List<SqlParameter>
            {
                SQLParameter("UserId", UserId, 50),
                SQLParameter("NewPassword", request.NewPassword, 50),
                SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output)
            };
                }
                else
                {
                    sql = @"EXEC [dbo].ChangePassword @UserId, @NewPassword, @CurrentPassword, @Response = @Response OUTPUT";
                    parms = new List<SqlParameter>
            {
                SQLParameter("UserId", UserId, 50),
                SQLParameter("NewPassword", request.NewPassword, 50),
                SQLParameter("CurrentPassword", request.CurrentPassword, 50),
                SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output)
            };
                }

                var result = _dbContext.Database.ExecuteSqlRaw(sql, parms.ToArray());
                var sqlResponse = ReadProcResponse(parms.First(x => x.ParameterName == "@Response").Value.ToString());

                rEntity.StatusCode = sqlResponse.Status;
                rEntity.Message = sqlResponse.Response;
                return Ok(rEntity);
            }
            catch (Exception)
            {
                rEntity.Message = "An error occurred while processing the request";
                rEntity.StatusCode = 500;
                return Ok(rEntity);
            }
        }

        [Authorize]
        [HttpPost]
        [Route("DeleteUserAccount")]
        public async Task<IActionResult> DeleteUserAccount() // Created & Modified by tufail
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "User not authenticated");
                    return BadRequest(errorResponse);
                }

                string userId = userIdClaim.Value;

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

                // Check if the user exists in the UserDetails table
                var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == userId);

                if (user == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "User not found");
                    return NotFound(errorResponse);
                }

                // Update the IsActive field to false in UserDetails Table
                user.IsActive = false;

                _dbContext.UserDetails.Update(user);

                // Check if the user exists in the LoginDetails table
                var loginDetails = await _dbContext.LoginDetails.FirstOrDefaultAsync(ld => ld.UserId == userId);
                if (loginDetails != null)
                {
                    // Update the IsActive field to false in LoginDetails
                    loginDetails.IsActive = false;
                    _dbContext.LoginDetails.Update(loginDetails);
                }

                await _dbContext.SaveChangesAsync();

                // Prepare success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Account deleted successfully.",
                    Details = (object)null
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [Authorize]
        [HttpPost]
        [Route("GetContentPages")]
        public async Task<IActionResult> GetContentPages() // Created & Modified by tufail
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

                // Get the host URL dynamically
                var baseUrl = $"{Request.Scheme}://{Request.Host.Value}";                

                // Fetch the IsNotification status for the most recent token
                var isNotification = await _dbContext.UserDeviceTokens
                    .Where(udt => udt.UserID == userId && udt.IsActive)
                    .OrderByDescending(udt => udt.CreatedOn) // Sort by creation date
                    .Select(udt => udt.IsNotification)
                    .FirstOrDefaultAsync();

                var recordExist = await _dbContext.UserDeviceTokens
                    .Where(udt => udt.UserID == userId && udt.IsActive)
                    .FirstOrDefaultAsync();

                // Define the viewModel outside the conditional blocks
                ContentViewModel viewModel;

                if (baseUrl == "https://trukastapps.augursapps.com") //Testing Server
                {
                    if (recordExist == null)
                    {
                        // Prepare viewModel for no record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"https://trukastadmin.augursapps.com/content/AboutUs",
                            PrivacyURL = $"https://trukastadmin.augursapps.com/content/privacypolicy",
                            TermURL = $"https://trukastadmin.augursapps.com/content/TermsAndCondition",
                            IsNotification = true,
                            IsFirstTime = true
                        };
                    }
                    else
                    {
                        // Prepare viewModel for record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"https://trukastadmin.augursapps.com/content/AboutUs",
                            PrivacyURL = $"https://trukastadmin.augursapps.com/content/privacypolicy",
                            TermURL = $"https://trukastadmin.augursapps.com/content/TermsAndCondition",
                            IsNotification = isNotification,
                            IsFirstTime = false
                        };
                    }
                }
                else if (baseUrl == "https://api.trucastserver.com" || baseUrl == "https://localhost:7022") // Truecastserver
                {
                    if (recordExist == null)
                    {
                        // Prepare viewModel for no record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"https://admin.trucastserver.com/content/AboutUs",
                            PrivacyURL = $"https://admin.trucastserver.com/content/privacypolicy",
                            TermURL = $"https://admin.trucastserver.com/content/TermsAndCondition",
                            IsNotification = true,
                            IsFirstTime = true
                        };
                    }
                    else
                    {
                        // Prepare viewModel for record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"https://admin.trucastserver.com/content/AboutUs",
                            PrivacyURL = $"https://admin.trucastserver.com/content/privacypolicy",
                            TermURL = $"https://admin.trucastserver.com/content/TermsAndCondition",
                            IsNotification = isNotification,
                            IsFirstTime = false
                        };
                    }
                }
                else // Dynamicly get the url and concatenate
                {
                    if (recordExist == null)
                    {
                        // Prepare viewModel for no record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"{baseUrl}/content/AboutUs",
                            PrivacyURL = $"{baseUrl}/content/privacypolicy",
                            TermURL = $"{baseUrl}/content/TermsAndCondition",
                            IsNotification = true,
                            IsFirstTime = true
                        };
                    }
                    else
                    {
                        // Prepare viewModel for record found
                        viewModel = new ContentViewModel
                        {
                            AboutURL = $"{baseUrl}/content/AboutUs",
                            PrivacyURL = $"{baseUrl}/content/privacypolicy",
                            TermURL = $"{baseUrl}/content/TermsAndCondition",
                            IsNotification = isNotification,
                            IsFirstTime = false
                        };
                    }
                }

                var successResponse = new
                {
                    Status = 200,
                    Message = "Content Pages Fetched Successfully.",
                    Details = viewModel
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

    }
}
