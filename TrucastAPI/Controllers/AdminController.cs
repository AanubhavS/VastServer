using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;
using static Google.Apis.Requests.BatchRequest;

namespace TrueCastMobileAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class AdminController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;
        private readonly ErrorResponseService _errorResponseService;
        private readonly GeneralService _generalService;

        public AdminController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, EmailService emailService, ErrorResponseService errorResponseService, GeneralService generalService)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
            _emailService = emailService;
            _errorResponseService = errorResponseService;
            _generalService = generalService;
        }
        /// <summary>
        /// Admin Get user detail
        /// </summary>
        /// <param name="UserId"></param>
        /// <returns></returns>
        [Authorize]
        [HttpPost]
        [Route("GetUserDetailsAdmin")]
        public async Task<IActionResult> GetUserDetailsAdmin([FromForm] string UserId)
        {
            ResponseData1 rEntity = new ResponseData1();
            if (!string.IsNullOrEmpty(UserId))
            {
                try
                {
                    string scheme = HttpContext.Request.Scheme; // Use HttpContext if available
                    string host = HttpContext.Request.Host.Value; // Use HttpContext if available
                    string hostedUrl = $"{scheme}://{host}";
                    string imageUrl = $"{hostedUrl}/Documents/Users/Images/avatar-default.jpg";
                    UserDetail model = new UserDetail();
                    model.ProfilePic = "avatar-default.jpg";
                    model.FirstName = "Admin";
                    rEntity.StatusCode = 200;
                    var getUserDetails = await _dbContext.UserDetails.Where(x => x.UserId == UserId).FirstOrDefaultAsync();
                    if (getUserDetails != null)
                    {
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
                        rEntity.Details = getUserDetails;
                    }
                    else
                        rEntity.Details = model;
                    return Ok(rEntity);
                }
                catch
                {
                    rEntity.Message = "An error occurred while processing request";
                    rEntity.StatusCode = 500;
                    return Ok(rEntity);
                }
            }
            else
            {
                rEntity.Message = "Value can not be null or empty";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }
        }
        /// <summary>
        /// Admin Update profile details
        /// </summary>
        /// <param name="model"></param>
        /// <param name="UserId"></param>
        /// <returns></returns>
        [Authorize]
        [HttpPost]
        [Route("UpdateUserProfileAdmin")]
        public async Task<IActionResult> UpdateUserProfileAdmin([FromForm] UserUpdateModel model, [FromForm] string UserId)
        {


            ResponseData rEntity = new ResponseData();
            try
            {
                string IMRole = "";
                rEntity.StatusCode = 201;
                rEntity.Message = "User details not found";
                var getUser = await _dbContext.UserDetails.Where(x => x.UserId == UserId).FirstOrDefaultAsync();
                if (getUser != null && (getUser.UserRole==1 || getUser.UserRole==2))
                {
                    if (getUser.UserRole == 1)
                        IMRole = "Admin";
                    else
                        IMRole = "User Name";
                }
                if (string.IsNullOrEmpty(model.Name))
                {
                    rEntity.Message = "Enter " + IMRole;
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
                if (string.IsNullOrEmpty(model.PhoneNumber))
                {
                    rEntity.Message = "Enter Phone Number";
                    rEntity.StatusCode = 400;
                    return Ok(rEntity);
                }
                if (getUser != null)
                {
                    
                    var getUserLogin = await _dbContext.LoginDetails.Where(x => x.UserId == getUser.UserId).FirstOrDefaultAsync();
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
                    _dbContext.Entry(getUser).State = EntityState.Modified;
                    await _dbContext.SaveChangesAsync();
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
        /// <summary>
        /// Change USer password by admin
        /// </summary>
        /// <param name="NewPassword"></param>
        /// <param name="UserId"></param>
        /// <returns></returns>
        [Authorize]
        [HttpPost]
        [Route("ChangeUserPasswordAdmin")]
        public async Task<IActionResult> ChangeUserPasswordAdmin([FromForm] string? NewPassword, [FromForm] string? UserId)
        {
            ResponseData rEntity = new ResponseData();
            if (!string.IsNullOrEmpty(NewPassword))
            {
                if (NewPassword.Length < 6)
                {
                    rEntity.Message = "Password must be atleast 6 characters";
                    rEntity.StatusCode = 201;
                    return Ok(rEntity);
                }
            }
            else
            {
                rEntity.Message = "Enter new password";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }
            if (string.IsNullOrEmpty(UserId))
            {
                rEntity.Message = "Please enter User Id";
                rEntity.StatusCode = 201;
                return Ok(rEntity);
            }
            else
            {
                UserDetail details = _dbContext.UserDetails.FirstOrDefault(x => x.UserId == UserId||x.UserEmail==UserId);
                if (details == null)
                {
                    rEntity.Message = "Not Found";
                    rEntity.StatusCode = 400;
                    return Ok(rEntity);
                }
            }
            try
            {
                string sql = "";
                List<SqlParameter> parms = new();
                sql = @"EXEC [dbo].ChangePasswordForgot @UserId, @NewPassword, @Response = @Response OUTPUT";
                parms = new List<SqlParameter>
                            {
                                SQLParameter("UserId", UserId, 50),
                                SQLParameter("NewPassword", NewPassword, 50),
                                SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output)
                            };
                var result = _dbContext.Database.ExecuteSqlRaw(sql, parms.ToArray());
                var sqlResponse = ReadProcResponse(parms.FirstOrDefault(x => x.ParameterName == "@Response").Value.ToString());
                rEntity.StatusCode = sqlResponse.Status;
                rEntity.Message = sqlResponse.Response;
              
                    return Ok(rEntity);
                // _tokenBlacklistService.RevokeAllTokensForUser(UserId);

            }
            catch
            {
                rEntity.Message = "An error occurred while processing request";
                rEntity.StatusCode = 500;
                return Ok(rEntity);
            }
        }

        // POST: Deactivate or Activate User Account by Admin
        [Authorize]
        [HttpPost]
        [Route("DeleteRestoreUserAccountAdmin")]
        public async Task<IActionResult> DeleteRestoreUserAccountAdmin(UserDetailRequestDto model) // Created & Modified by tufail
        {
            if (model == null || string.IsNullOrEmpty(model.UserId))
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }

            try
            {
                // Find the user by UserID
                var user = await _dbContext.UserDetails.FirstOrDefaultAsync(u => u.UserId == model.UserId);
                if (user == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "User not found");
                    return NotFound(errorResponse);
                }

                // Set IsActive to the value provided in the request
                user.IsActive = model.IsActive;

                // Update the user in the database
                _dbContext.UserDetails.Update(user);

                // Find the user by UserID in LoginDetails table
                var loginDetails = await _dbContext.LoginDetails.FirstOrDefaultAsync(ld => ld.UserId == model.UserId);
                if (loginDetails != null)
                {
                    // Set IsActive to the value provided in the request for LoginDetails
                    loginDetails.IsActive = model.IsActive;
                    _dbContext.LoginDetails.Update(loginDetails);
                }

                // Find the user by UserID in UserDeviceTokens table
                var userDeviceTokens = await _dbContext.UserDeviceTokens
                                                        .Where(udt => udt.UserID == model.UserId)
                                                        .ToListAsync(); // Fetch all tokens for the user

                if (userDeviceTokens.Any())
                {
                    foreach (var token in userDeviceTokens)
                    {
                        token.IsActive = model.IsActive; // Update IsActive status
                    }

                    _dbContext.UserDeviceTokens.UpdateRange(userDeviceTokens); // Update all IsActive state associated with UserID
                }

                await _dbContext.SaveChangesAsync();

                // Return success response
                var response = new
                {
                    Status = 200,
                    Message = $"User account {(model.IsActive ? "activated" : "deactivated")} successfully.",
                    Details = (object)null // Details set to null
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        // GET: List of All Users
        [Authorize]
        [HttpGet]
        [Route("GetAllUsersAdmin")]
        public async Task<IActionResult> GetAllUsersAdmin()
        {
            try
            {
                // Fetch all users
                var users = await _dbContext.UserDetails
                    .Select(u => new
                    {
                        u.Id,
                        u.UserId,
                        u.FirstName,
                        u.UserEmail,
                        u.PhoneNumber,
                        u.Address,
                        u.UserRole,
                        u.CreatedOn,
                        u.ProfilePic,
                        IsActiveStatus = u.IsActive ? "Active" : "Inactive" // Map IsActive to "Active"/"Inactive"
                    })
                    .ToListAsync();

                if (!users.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No users found");
                    return NotFound(errorResponse);
                }
       
                // success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Users fetched successfully",
                    Details = users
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
        [HttpGet]
        [Route("GetAllUsersAdminPagination")]
        public async Task<IActionResult> GetAllUsersAdminPagination(int page = 1, int pageSize = 10, string searchQuery = "")
        {
            try
            {
                var usersQuery = _dbContext.UserDetails.Where(u=>u.UserRole!=1).AsQueryable();

                // Apply search filter
                if (!string.IsNullOrEmpty(searchQuery))
                {
                    usersQuery = usersQuery.Where(u => u.FirstName.Contains(searchQuery) || u.UserEmail.Contains(searchQuery));
                }

                var users = await usersQuery
                    .OrderBy(u => u.Id) // Ensure consistent ordering
                    .Skip((page - 1) * pageSize)
                    .Take(pageSize)
                    .Select(u => new
                    {
                        u.Id,
                        u.UserId,
                        u.FirstName,
                        u.UserEmail,
                        u.PhoneNumber,
                        u.Address,
                        UserRole=_generalService.GetRoleName(u.UserRole),
                        u.CreatedOn,
                        u.ProfilePic,
                        IsActiveStatus = u.IsActive ? "Active" : "Inactive"
                    })
                    .ToListAsync();

                if (!users.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No users found");
                    return NotFound(errorResponse);
                }

                var successResponse = new
                {
                    Status = 200,
                    Message = "Users fetched successfully",
                    Details = users
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }


        // POST: Get User and Channel Counts
        [Authorize]
        [HttpPost]
        [Route("GetUserAndChannelCounts")]
        public IActionResult GetUserAndChannelCounts()
        {
            try
            {
                var counts = new Count
                {
                    UserTotalCount = _dbContext.UserDetails.Count(),
                    UserActiveCount = _dbContext.UserDetails.Count(u => u.IsActive),
                    UserInactiveCount = _dbContext.UserDetails.Count(u => !u.IsActive),
                    ChannelTotalCount = _dbContext.ChannelDetails.Count(),
                    ChannelActiveCount = _dbContext.ChannelDetails.Count(c => c.IsActive),
                    ChannelInactiveCount = _dbContext.ChannelDetails.Count(c => !c.IsActive)
                };

                // success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Count fetched successfully",
                    Details = counts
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
        [Route("UserOfflineMusic")]
        [RequestSizeLimit(500_000_000)] // Optional: Increase upload limit to ~100 MB
        public async Task<IActionResult> UserOfflineMusic([FromForm] UserOfflineMusicModel offlineMusic)
        {
            ResponseData response = new ResponseData();
            try
            {
                if (offlineMusic.Music == null || offlineMusic.Music.Length == 0)
                    return BadRequest("No file uploaded.");

                if (!offlineMusic.Music.FileName.EndsWith(".mp3", StringComparison.OrdinalIgnoreCase))
                    return BadRequest("Only MP3 files are allowed.");

                var fileName = $"{Guid.NewGuid()}_{Path.GetFileName(offlineMusic.Music.FileName)}";
                var relativePath = Path.Combine("UploadedMusic", fileName);
                var absolutePath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", relativePath);

                var uploadsFolder = Path.GetDirectoryName(absolutePath);
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                using (var stream = new FileStream(absolutePath, FileMode.Create))
                {
                    await offlineMusic.Music.CopyToAsync(stream);
                }

                var userIds = System.Text.Json.JsonSerializer.Deserialize<List<string>>(offlineMusic.UserId);
                var existingUsers = await _dbContext.UserOfflineMusics
                    .Where(x => userIds.Contains(x.UserId))
                    .ToListAsync();

                var now = DateTime.Now.Date;
                string finalMusicPath = "\\" + relativePath.Replace("/", "\\");

                foreach (var userId in userIds)
                {
                    var existing = existingUsers.FirstOrDefault(x => x.UserId == userId);
                    if (existing != null)
                    {
                        // Update existing
                        existing.Music = finalMusicPath;
                        existing.UploadedOn = now;
                    }
                    else
                    {
                        // Create new
                        _dbContext.UserOfflineMusics.Add(new UserOfflineMusic
                        {
                            UserId = userId,
                            Music = finalMusicPath,
                            UploadedOn = now
                        });
                    }
                }

                await _dbContext.SaveChangesAsync();

                response.StatusCode = 200;
                response.Message = "Offline music updated successfully for all users.";
                return Ok(response);
            }
            catch (Exception ex)
            {
                response.Message = "Internal Server Error: " + ex.Message;
                response.StatusCode = 500;
                return StatusCode(500, response);
            }
        }

		[Authorize]
		[HttpGet]
		[Route("GetAllChannelOfflineMusic")]
		public async Task<IActionResult> GetAllChannelOfflineMusic()
		{
			ResponseData response = new();
			try
			{
				var channellist = await _dbContext.ChannelDetails.Where(x => x.IsActive == true).Select(x => new { x.ID, x.ChannelName }).ToListAsync();
				if (channellist.Count > 0)
				{
					response.StatusCode = 200;
					response.Message = "Channels found successfully";
					response.Details = channellist;
				}
				else
				{
					response.StatusCode = 201;
					response.Message = "Channels not found";
				}
				return Ok(response);
			}
			catch (Exception ex)
			{
				response.StatusCode = 500;
				response.Message = "Internal server error: " + ex.Message;
				return StatusCode(500, response);
			}
		}

		[Authorize]
		[HttpPost]
		[Route("GetUsersByChannel")]
		public async Task<IActionResult> GetUsersByChannel([FromBody] List<int> ChannelIds)
		{
			ResponseData response = new();
			try
			{
				response.StatusCode = 201;
				response.Message = "Channel not found";
				List<int> userIds = new List<int>();
				List<string> usersId = new List<string>();
				var userchannellist = await _dbContext.UserChannelMapping.Where(x => x.IsActive == true).ToListAsync();
				var userlist = await _dbContext.UserDetails.Where(x => x.IsActive == true).ToListAsync();
				if (userchannellist.Count > 0)
				{
					foreach (var channel in ChannelIds)
					{
						var id = userchannellist.Where(x => x.ChannelID == channel).Select(x => x.UserID).ToList();
						userIds.AddRange(id.Where(i => i.HasValue).Select(i => i.Value));
					}
					if (userIds.Count > 0)
					{
						var ids = userIds.Distinct();
						foreach (var user in ids)
						{
							var UserID = userlist.Where(x => x.Id == user).Select(x => x.UserId).FirstOrDefault();
							usersId.Add(UserID);
						}
						response.Details = usersId;
						response.Message = "User found successfully";
						response.StatusCode = 200;
					}
				}
				return Ok(response);
			}
			catch (Exception ex)
			{

				response.StatusCode = 500;
				response.Message = "Internal server error: " + ex.Message;
				return StatusCode(500, response);
			}
		}

		[Authorize]
		[HttpGet]
		[Route("GetAllUserOfflineMusic")]
		public async Task<IActionResult> GetAllUserOfflineMusic()
		{
			ResponseData response = new ResponseData();

			try
			{
				var musicList = await _dbContext.UserOfflineMusics.ToListAsync();
				var baseUrl = $"{Request.Scheme}://{Request.Host}";

				List<UserOfflineMusicResult> list = new List<UserOfflineMusicResult>();

				foreach (var item in musicList)
				{
					var fullMusicUrl = $"{baseUrl}/{item.Music.Replace("\\", "/")}".Replace("wwwroot/", "");
					var users = await _dbContext.UserDetails.Where(x => x.UserId == item.UserId).FirstOrDefaultAsync();
					if (users == null) continue;
					UserOfflineMusicResult model = new UserOfflineMusicResult
					{
						UserId = item.UserId,
						UserName = users.FirstName,
						Music = fullMusicUrl, // Return a URL string, not IFormFile
						UploadedOn = item.UploadedOn
					};

					list.Add(model);
				}

				response.StatusCode = 200;
				response.Message = "Data fetched successfully";
				response.Details = list;

				return Ok(response);
			}
			catch (Exception ex)
			{
				response.StatusCode = 500;
				response.Message = "Internal server error: " + ex.Message;
				return StatusCode(500, response);
			}
		}

	}
}
