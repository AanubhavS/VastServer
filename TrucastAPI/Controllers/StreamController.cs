using Azure.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Net.Mail;
using System.Security.Claims;
using System.Text;
using System.Text.RegularExpressions;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class StreamController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;
        public StreamController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, EmailService emailService)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
            _emailService = emailService;
        }
        // Helper method to save an uploaded image and return the file path
        private async Task<string> SaveImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            // Define the target folder path (Documents/Users/Images)
            string uploadFolder = Path.Combine("Documents", "Users", "Images");
            string folderPath = Path.Combine(_hostEnvironment.WebRootPath, uploadFolder);

            // Ensure the folder exists
            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            // Generate unique filename
            string uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(imageFile.FileName);

            // Full path to save the image
            string filePath = Path.Combine(folderPath, uniqueFileName);

            // Copy the file to the target folder
            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }

            // Return the relative path to store in the database
            return Path.Combine(uploadFolder, uniqueFileName).Replace("\\", "/"); // Ensure correct URL format
        }

        [AllowAnonymous]
        [HttpPost]
        [Route("CreateNewUserStream")]
        public async Task<IActionResult> CreateNewUserStream([FromForm] NewUserModelStream model)
        {
            ResponseData rEntity = new ResponseData();

            try
            {
                // Check if email already exists
                bool emailExists = await _dbContext.UserDetails
                    .AnyAsync(u => u.UserEmail.ToLower() == model.EmailAddress.ToLower());

                if (emailExists)
                {
                    rEntity.Message = "Email already exists.";
                    rEntity.StatusCode = 409; // Conflict
                    return Conflict(rEntity); // or return Ok(rEntity) if you prefer that style
                }

                // Save profile picture
                string imagePath = await SaveImage(model.UserPic);

                if (!string.IsNullOrEmpty(model.UserRole))
                {
                    int RoleId = _dbContext.UserRoles
                        .FirstOrDefault(x => x.Role.ToLower() == model.UserRole.ToLower())?.Id ?? 0;

                    var sql = @"EXEC [dbo].AddNewUsers 
                            @FirstName,@PhoneNumber,@EmailAddress,@UserPic,@Password,
                            @UserRole,@Address,@Response = @Response OUTPUT,@UserId = @UserId OUTPUT";

                    var parms = new List<SqlParameter>
            {
                SQLParameter("FirstName", model.Name, 50),
                SQLParameter("PhoneNumber", string.IsNullOrEmpty(model.PhoneNumber) ? "" : model.PhoneNumber, 50),
                SQLParameter("EmailAddress", model.EmailAddress, 255),
                SQLParameter("UserPic", imagePath, 500),
                SQLParameter("Password", model.Password, 100),
                SQLParameter("UserRole", RoleId),
                SQLParameter("Address", string.IsNullOrEmpty(model.Address) ? "" : model.Address, 500),
                SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output),
                SQLParameter("UserId", string.Empty, 200, System.Data.ParameterDirection.Output)
            };

                    var result = _dbContext.Database.ExecuteSqlRaw(sql, parms.ToArray());
                    var sqlResponse = ReadProcResponse(parms.First(x => x.ParameterName == "@Response").Value.ToString());
                    var sqlUsrId = parms.First(x => x.ParameterName == "@UserId").Value.ToString();

                    rEntity.Message = sqlResponse.Response;
                    rEntity.StatusCode = sqlResponse.Status;
                    rEntity.Details = new { OTP = "1111", UserId = sqlUsrId };
                    return Ok(rEntity);
                }
                else
                {
                    rEntity.Message = "Role not found.";
                    rEntity.StatusCode = 400;
                    rEntity.Details = model;
                    return BadRequest(rEntity);
                }
            }
            catch (Exception ex)
            {
                rEntity.Message = "Server error: " + ex.Message;
                rEntity.StatusCode = 500;
                return StatusCode(500, rEntity);
            }
        }

        [AllowAnonymous]
        [HttpPost]
        [Route("GetUserData")]
        public async Task<IActionResult> GetUserData([FromForm] string userID)
        {
            ResponseData rEntity = new ResponseData();
            try
            {
               

                var user = await _dbContext.UserDetails.FirstOrDefaultAsync(x => x.UserId == userID);
                if (user == null)
                {
                    rEntity.Message = "User not found.";
                    rEntity.StatusCode = 404;
                    return NotFound(rEntity);
                }

                var userData = new UserViewModel
                {
                    Name = user.FirstName,
                    EmailAddress = user.UserEmail,
                    PhoneNumber = user.PhoneNumber,
                    Address = user.Address,
                    ProfilePicPath = user.ProfilePic // e.g., "Documents/Users/Images/abc.jpg"
                };

                rEntity.Message = "User fetched successfully.";
                rEntity.StatusCode = 200;
                rEntity.Details = userData;
                return Ok(rEntity);
            }
            catch (Exception ex)
            {
                rEntity.Message = "An error occurred: " + ex.Message;
                rEntity.StatusCode = 500;
                return StatusCode(500, rEntity);
            }
        }


        [AllowAnonymous]
        [HttpPost]
        [Route("VerifyLoginStream")]
        public async Task<IActionResult> VerifyLoginStream(LoginRequest request)
        {
            ResponseData rEntity = new ResponseData();
            string scheme = HttpContext.Request.Scheme;
            string host = HttpContext.Request.Host.Value;
            string hostedUrl = $"{scheme}://{host}";
            try
            {
                string IMRole = "";
                UserRole role = await _dbContext.UserRoles.FirstOrDefaultAsync(x => x.Role.ToLower() == request.UserRole.ToLower());
                if (role != null)
                {
                    int roleId = role.Id;
                    LoginResponse model = new();
                    var sql = @"EXEC [dbo].ValidateLogin @UserName, @Password, @UserRole, @Response = @Response OUTPUT";
                    var parms = new List<SqlParameter>
        {
            SQLParameter("UserName", request.UserId, 50),
            SQLParameter("Password", request.Password, 50),
            SQLParameter("UserRole", roleId),
            SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output)
        };
                    var result = _dbContext.Database.ExecuteSqlRaw(sql, parms.ToArray());
                    var sqlResponse = ReadProcResponse(parms.FirstOrDefault(x => x.ParameterName == "@Response").Value.ToString());

                    if (sqlResponse.Status == 102)
                    {
                        bool ValidUser = false;
                        var getLoginDetails = await _dbContext.UserDetails
                            .Where(x => x.UserId == request.UserId ||x.FirstName==request.UserId || x.UserEmail == request.UserId)
                            .FirstOrDefaultAsync();

                        if (getLoginDetails != null)
                        {
                            model.UserType = request.UserRole;
                            model.UserRole = request.UserRole;
                            model.UserId = getLoginDetails.UserId;
                            model.Name = getLoginDetails.FirstName;
                            model.UserEmail = getLoginDetails?.UserEmail ?? string.Empty;
                            model.MobileNumber = getLoginDetails?.PhoneNumber ?? string.Empty;
                            model.ProfilePic = getLoginDetails?.ProfilePic == null
                                ? $"{hostedUrl}/Documents/Users/Images/avatar-default.jpg"
                                : $"{hostedUrl}/Documents/Users/Images/{getLoginDetails.ProfilePic}";
                            ValidUser = true;

                            // Check for FcmDeviceToken in UserDeviceTokens table
                            var hasFcmDeviceToken = await _dbContext.UserDeviceTokens
                                .AnyAsync(udt => udt.UserID == getLoginDetails.UserId && udt.FcmDeviceToken == request.FcmDeviceToken && udt.IsActive == true);
                            var offlineMusic = await _dbContext.UserOfflineMusics.Where(m => m.UserId == getLoginDetails.UserId).FirstOrDefaultAsync();

                            model.UserOfflineMusic = (offlineMusic != null && !string.IsNullOrEmpty(offlineMusic.Music))
                                ? $"{hostedUrl}{offlineMusic.Music.Replace("\\", "/")}"
                                : $"{hostedUrl}/UploadedMusic/NoAudio.Mp3";

                            model.IsFirstTime = !hasFcmDeviceToken;
                        }
                        else
                        {
                            rEntity.Message = request.UserRole + " not found";
                            rEntity.StatusCode = 401;
                            return Ok(rEntity);
                        }

                        if (ValidUser)
                        {
                            // _tokenBlacklistService.RevokeAllTokensForUser(model.UserId);

                            var UserDetail = await _dbContext.UserDetails
                                .Where(x => x.UserEmail == request.UserId || x.FirstName==request.UserId || x.UserId == request.UserId)
                                .FirstOrDefaultAsync();
                            string RoleName = UserDetail.UserRole == 1 ? "Admin" : "User";
                            var claims = new[]
                            {
                new Claim(ClaimTypes.Name, model.UserId),
                new Claim(ClaimTypes.Email, model.UserEmail),
                new Claim(ClaimTypes.Role, RoleName)
            };

                            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                            var token = new JwtSecurityToken(
                                _configuration["Jwt:Issuer"],
                                _configuration["Jwt:Audience"],
                                claims,
                                expires: DateTime.Now.AddYears(1),
                                signingCredentials: credentials);
                            var tokenString = new JwtSecurityTokenHandler().WriteToken(token);



                            rEntity.Token = tokenString;
                            UserSession session = new()
                            {
                                Email = model.UserEmail,
                                Username = model.UserId,
                                Token = tokenString,
                                LoginTime = DateTime.Now
                            };
                            await _dbContext.UserSessions.AddAsync(session);
                            await _dbContext.SaveChangesAsync();
                        }

                        model.Password = string.Empty;
                        rEntity.Message = "Logged In";
                        rEntity.StatusCode = 200;
                        rEntity.Details = model;
                        return Ok(rEntity);
                    }
                    else if (sqlResponse.Status == 201)
                    {
                        rEntity.Message = "Incorrect Password";
                        rEntity.StatusCode = 201;
                        return Ok(rEntity);
                    }
                    else
                    {
                        rEntity.Message = request.UserRole + " not found";
                        rEntity.StatusCode = 401;
                        return Ok(rEntity);
                    }
                }
                else
                {
                    rEntity.Message = $"Entered role '{request.UserRole}' is not valid";
                    rEntity.StatusCode = 401;
                    return Ok(rEntity);
                }
            }
            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return Ok(rEntity);
            }
        }
        [AllowAnonymous]
        [HttpPost]
        [Route("UpdateUserProfile")]
        public async Task<IActionResult> UpdateUserProfile([FromForm] UserUpdateModel model, [FromForm] string UserId)
        {


            ResponseData rEntity = new ResponseData();
            try
            {
                string IMRole = "";
                rEntity.StatusCode = 201;
                rEntity.Message = "User details not found";
                var getUser = await _dbContext.UserDetails.Where(x => x.UserId == UserId).FirstOrDefaultAsync();
                if (getUser != null && (getUser.UserRole == 1 || getUser.UserRole == 2))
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
                    if (model.UserPic != null && model.UserPic.Length != 0)
                    {
                        var fileName = model.UserPic.FileName;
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
                            await model.UserPic.CopyToAsync(stream);
                        }
                        getUser.ProfilePic = "/Documents/Users/Images/" + SvefileName + extension;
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

        [Authorize]
        [HttpGet]
        [Route("GetChannelList")]
        public async Task<ResponseData> GetChannelList()
        {
            ResponseData rEntity = new ResponseData();
            List<ChannelListModel> channelsList = new List<ChannelListModel>();
            try
            {
                var userId = User.FindFirst(ClaimTypes.Name)?.Value;
                var userDetails = await _dbContext.UserDetails.Where(x => x.UserId == userId).FirstOrDefaultAsync();
                string scheme = HttpContext.Request.Scheme;
                string host = HttpContext.Request.Host.Value;
                string hostedUrl = $"{scheme}://{host}";
                if (userDetails != null)
                {
                    var channelScheduler = await _dbContext.UserChannelMapping.Where(x => x.UserID == userDetails.Id && x.IsActive == true).ToListAsync();

                    var offlineMusic = await _dbContext.UserOfflineMusics.Where(m => m.UserId == userDetails.UserId).FirstOrDefaultAsync();

                   var UserOfflineMusic = (offlineMusic != null && !string.IsNullOrEmpty(offlineMusic.Music))
                        ? $"{hostedUrl}{offlineMusic.Music.Replace("\\", "/")}"
                        : $"{hostedUrl}/UploadedMusic/NoAudio.Mp3";

            
                    foreach (var item in channelScheduler)
                    {
                        var channels = await _dbContext.ChannelDetails.Where(x => x.ID == item.ChannelID).FirstOrDefaultAsync();
                        ChannelListModel model = new ChannelListModel();
                        if (channels != null)
                        {
                            model.ChannelName = channels.ChannelName;
                            model.Description = channels.Description;
                            model.Link = channels.Link;
                            model.Logo = $"{hostedUrl}/{channels.Logo}";
                            model.Banner = $"{hostedUrl}/{channels.Banner}";
                            model.YoutubeLink = channels.YoutubeLink;
                            model.InstagramLink = channels.InstagramLink;
                            model.FacebookLink = channels.FacebookLink;
                            model.SnapchatLink = channels.SnapchatLink;
                            model.TwitterLink = channels.TwitterLink;
                            model.IsActive = channels.IsActive;
                            model.CreatedAt = channels.CreatedAt;
                            model.ArtistName = channels.ArtistName;
                            model.TitleName = channels.TitleName;
                            model.PlayerLogo = !string.IsNullOrEmpty(channels.PlayerLogo) ? $"{hostedUrl}/{channels.PlayerLogo}" : "";
                            model.AdBannerLeft = !string.IsNullOrEmpty(channels.AdBannerLeft) ? $"{hostedUrl}/{channels.AdBannerLeft}" : "";
                            model.AdBannerRight = !string.IsNullOrEmpty(channels.AdBannerRight) ? $"{hostedUrl}/{channels.AdBannerRight}" : "";
                            model.StreamId = channels.StreamId;
                            model.AdLink = channels.AdLink;
                            model.TopBarColor = channels.TopBarColor;
                            model.FooterColor = channels.FooterColor;
                            model.BodyColor1 = channels.BodyColor1;
                            model.BodyColor2 = channels.BodyColor2;
                            model.ArtistBG = channels.ArtistBG;
                            model.AdBG = channels.AdBG;
                            //model.ListHeading = channels.list;
                            model.ListColor = channels.ListColor;
                            model.TikTokLink = channels.TikTokLink;
                            model.AlbumFontColor = channels.AlbumFontColor;
                            model.ArtistFontColor = channels.ArtistFontColor;
                            model.ListHeadingColor = channels.ListHeadingColor;
                            model.PlayerBackColor = channels.PlayerBackColor;
                            model.PlayerAlbumColor = channels.PlayerAlbumColor;
                            model.PlayerArtistColor = channels.PlayerArtistColor;
                            model.ZipCode = channels.ZipCode;
                            model.TopBarIconColor = channels.TopBarIconColor;
                            model.ExternalGroup = channels.ExternalGroup;
                            model.UserOfflineMusic= UserOfflineMusic;
                        }
                        channelsList.Add(model);
                    }
                }
                rEntity.Details = channelsList;
                rEntity.Message = "Channel fetch successfully";
                rEntity.StatusCode = 200;

            }

            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                throw;
            }
            return rEntity;

        }


        [AllowAnonymous]
        [HttpPost]
        [Route("ForgotPassword")]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request)
        {
            ResponseData rEntity = new ResponseData();
            try
            {
                if (string.IsNullOrEmpty(request.UserEmail))
                {
                    rEntity.StatusCode = 400;
                    rEntity.Message = "Enter Email";
                    rEntity.Details = new { Email = request.UserEmail };
                }
                else
                {
                    var getUser = await _dbContext.UserDetails
                        .Where(x => x.UserEmail == request.UserEmail && x.IsActive)
                        .FirstOrDefaultAsync();

                    if (getUser == null)
                    {
                        rEntity.StatusCode = 201;
                        rEntity.Message = "User details not found";
                        rEntity.Details = new { Email = request.UserEmail };
                        return Ok(rEntity);
                    }

                    // Generate OTP and update or create new OTP entry
                    Random random = new Random();
                    int otp = random.Next(1000, 10000);
                    string emailMessage = $"Use this OTP for password reset: <b>{otp}</b>";

                    var userOtp = await _dbContext.UsersOtps
                        .Where(x => x.UserId == getUser.UserId || x.UserId == request.UserEmail)
                        .FirstOrDefaultAsync();

                    if (userOtp != null)
                    {
                        userOtp.Otp = otp.ToString();
                        userOtp.GeneratedOn = DateTime.Now;
                        _dbContext.Entry(userOtp).State = EntityState.Modified;
                    }
                    else
                    {
                        userOtp = new UsersOtp
                        {
                            Otp = otp.ToString(),
                            GeneratedOn = DateTime.Now,
                            UserId = request.UserEmail
                        };
                        await _dbContext.AddAsync(userOtp);
                    }
                    await _dbContext.SaveChangesAsync();

                    // Send OTP email
                    await _emailService.SendEmail(getUser.UserEmail, "Password Reset OTP for Your TruKast Account", emailMessage, getUser.FirstName);

                    // Generate JWT token
                    string roleName = getUser.UserRole == 1 ? "Admin" : "User";
                    var claims = new[]
                    {
                new Claim(ClaimTypes.Name, getUser.UserId),
                new Claim(ClaimTypes.Email, getUser.UserEmail),
                new Claim(ClaimTypes.Role, roleName)
            };

                    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                    var token = new JwtSecurityToken(
                        _configuration["Jwt:Issuer"],
                        _configuration["Jwt:Audience"],
                        claims,
                        expires: DateTime.Now.AddYears(1),
                        signingCredentials: credentials);

                    string tokenString = new JwtSecurityTokenHandler().WriteToken(token);

                    // Set response details
                    rEntity.Token = tokenString;
                    rEntity.StatusCode = 200;
                    rEntity.Message = "Password reset OTP sent to your email";
                    rEntity.Details = new { Email = request.UserEmail };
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

        [AllowAnonymous]
        [HttpPost]
        [Route("VerifyOTP")]
        public async Task<IActionResult> VerifyOTP(VerifyOtpRequest request)
        {
            if (string.IsNullOrEmpty(request.UserId))
            {
                request.UserId = User.FindFirst(ClaimTypes.Name)?.Value;
            }

            ResponseData rEntity = new ResponseData();
            try
            {
                string otpRes = "1111"; // Default OTP for non-forgot use cases

                if (request.Type == "forgot")
                {
                    var otp = await _dbContext.UsersOtps.FirstOrDefaultAsync(x => x.UserId == request.UserId);

                    if (otp == null)
                    {
                        rEntity.Message = "OTP is not generated for this user";
                        rEntity.StatusCode = 400;
                        return Ok(rEntity);
                    }

                    // Check if the OTP has expired (10 minutes)
                    var otpExpirationTime = otp.GeneratedOn.AddMinutes(10); // Ensure OtpGeneratedAt is a DateTime field
                    if (DateTime.Now > otpExpirationTime)
                    {
                        rEntity.Message = "OTP has expired. Please resend OTP";
                        rEntity.StatusCode = 400;
                        return Ok(rEntity);
                    }

                    otpRes = otp.Otp;
                    if (otp.Otp != request.OTP)
                    {
                        rEntity.Message = "Invalid OTP";
                        rEntity.StatusCode = 400;
                        return Ok(rEntity);
                    }
                }
                else if (request.OTP != "1111")
                {
                    rEntity.Message = "Invalid OTP";
                    rEntity.StatusCode = 400;
                    return Ok(rEntity);
                }

                rEntity.Message = "OTP Verified";
                rEntity.StatusCode = 200;

                var userDetail = await _dbContext.LoginDetails
                    .FirstOrDefaultAsync(x => x.UserId == request.UserId || x.UserEmail == request.UserId);

                if (userDetail != null)
                {
                    userDetail.IsVerified = true;
                    _dbContext.Entry(userDetail).State = EntityState.Modified;
                    await _dbContext.SaveChangesAsync();

                    rEntity.Details = new
                    {
                        OTP = otpRes,
                        UserId = request.UserId,
                        UserRole = userDetail.UserRole == 1 ? "Admin" : "User"
                    };

                    // Optional: Revoke tokens for the user if needed
                    if (request.UserId != "Admin")
                    {
                        //_tokenBlacklistService.RevokeAllTokensForUser(userDetail.UserId);
                    }

                    // Create JWT token
                    var claims = new[]
                    {
                new Claim(ClaimTypes.Name, userDetail.UserId)
            };

                    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                    var token = new JwtSecurityToken(
                        _configuration["Jwt:Issuer"],
                        _configuration["Jwt:Audience"],
                        claims,
                        expires: DateTime.Now.AddYears(1),
                        signingCredentials: credentials);

                    rEntity.Token = new JwtSecurityTokenHandler().WriteToken(token);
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
        [AllowAnonymous]
        [HttpPost]
        [Route("ResendOTP")]
        public async Task<IActionResult> ResendOTP(ResendOtpRequest request)
        {
            ResponseData rEntity = new ResponseData();
            try
            {
                Random random = new Random();
                int otp = random.Next(1000, 9999); // Generate a new OTP

                var userOtp = await _dbContext.UsersOtps.FirstOrDefaultAsync(x => x.UserId == request.UserId);

                if (userOtp != null)
                {
                    userOtp.Otp = otp.ToString();
                    userOtp.GeneratedOn = DateTime.Now;
                    _dbContext.Entry(userOtp).State = EntityState.Modified;
                }
                else
                {
                    userOtp = new UsersOtp
                    {
                        UserId = request.UserId,
                        Otp = otp.ToString(),
                        GeneratedOn = DateTime.Now
                    };
                    await _dbContext.UsersOtps.AddAsync(userOtp);
                }

                await _dbContext.SaveChangesAsync();
                var getUser = await _dbContext.UserDetails
                        .Where(x => x.UserEmail == request.UserId && x.IsActive)
                        .FirstOrDefaultAsync();
                rEntity.Message = "OTP Resent";
                rEntity.StatusCode = 200;
                rEntity.Details = new { UserId = request.UserId };
                string emailMessage = $"Use this OTP for password reset: <b>{otp}</b>";
                await _emailService.SendEmail(getUser.UserEmail, "Password Reset OTP for Your StreamKast Account", emailMessage, getUser.FirstName);
                return Ok(rEntity);
            }
            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return Ok(rEntity);
            }
        }

        [AllowAnonymous]
        [HttpPost]
        [Route("ChangeUserPassword")]
        public async Task<IActionResult> ChangeUserPassword([FromBody] ChangePasswordRequest request)
        {
            ResponseData rEntity = new ResponseData();
            string UserId = string.Empty;

            if (request.Type == "forgot")

            {
                UserId = request.UserId;
            }
            else
            {
                UserId = User.FindFirst(ClaimTypes.Name)?.Value;

            }


            // Check if the account is deactivated
            var isUserDeactivated = await _dbContext.UserDetails
                .Where(ud => ud.UserId == UserId || ud.UserEmail == UserId)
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
    }
}
