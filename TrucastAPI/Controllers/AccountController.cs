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
    public class AccountController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        private readonly EmailService _emailService;
        private readonly GeneralService _generalService;
		public AccountController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, EmailService emailService, GeneralService generalService)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
            _emailService = emailService;
            _generalService = generalService;
        }
        [AllowAnonymous]
        [HttpPost]
        [Route("CreateNewUser")]
        public async Task<IActionResult> CreateNewUser(NewUserModel model)
        {

            ResponseData rEntity = new ResponseData();
            try
            {
                if(!string.IsNullOrEmpty(model.UserRole))
                { 
                int RoleId = _dbContext.UserRoles.FirstOrDefault(x => x.Role.ToLower() == model.UserRole.ToLower()).Id;
                var sql = @"EXEC [dbo].AddNewUsers @FirstName,@PhoneNumber, @EmailAddress,@UserPic, @Password, @UserRole, @Address,@Response = @Response OUTPUT, @UserId = @UserId OUTPUT";
                var parms = new List<SqlParameter>
                            {
                                SQLParameter("FirstName", model.Name, 50),
                                 SQLParameter("PhoneNumber", string.IsNullOrEmpty(model.PhoneNumber) ? "" : model.PhoneNumber, 50),
                                SQLParameter("EmailAddress", model.EmailAddress, 255),
                                SQLParameter("UserPic", "", 500),
                                SQLParameter("Password", model.Password, 100),
                                SQLParameter("UserRole", RoleId),
                                SQLParameter("Address",  string.IsNullOrEmpty(model.Address) ? "" : model.Address, 500),
                                SQLParameter("Response", string.Empty, 128, System.Data.ParameterDirection.Output),
                                SQLParameter("UserId", string.Empty, 200, System.Data.ParameterDirection.Output)
                            };
                var result = _dbContext.Database.ExecuteSqlRaw(sql, parms.ToArray());
                var sqlResponse = ReadProcResponse(parms.FirstOrDefault(x => x.ParameterName == "@Response").Value.ToString());
                var sqlUsrId = parms.FirstOrDefault(x => x.ParameterName == "@UserId").Value.ToString();
                rEntity.Message = sqlResponse.Response;
                rEntity.StatusCode = sqlResponse.Status;
                rEntity.Details = new { OTP = "1111", UserId = sqlUsrId };
                return Ok(rEntity);
                }
                else
                {
                    rEntity.Message = "role not found";
                    rEntity.StatusCode = 201;
                    rEntity.Details = model;
                    return Ok(rEntity);
                }
            }
            catch (Exception Ex)
            {
                rEntity.Message = Ex.Message;
                rEntity.StatusCode = 500;
                return Ok(rEntity);
            }
        }
        [AllowAnonymous]
        [HttpPost]
        [Route("VerifyLogin")]
        public async Task<IActionResult> VerifyLogin(LoginRequest request)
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
                            .Where(x => (x.UserId == request.UserId || x.UserEmail == request.UserId) && x.UserRole == roleId)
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
                            var offlineMusic = await _dbContext.UserOfflineMusics.Where(m => m.UserId == getLoginDetails.UserId).FirstOrDefaultAsync();

                            model.UserOfflineMusic = "";

                            // Check for FcmDeviceToken in UserDeviceTokens table

                            var hasFcmDeviceToken = await _dbContext.UserDeviceTokens
                                .AnyAsync(udt => udt.UserID == getLoginDetails.UserId && udt.FcmDeviceToken == request.FcmDeviceToken && udt.IsActive == true);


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
                                .Where(x => x.UserEmail == request.UserId)
                                .FirstOrDefaultAsync();
                            string RoleName =  UserDetail.UserRole == 1 ? "Admin" : "User";
                            var claims = new[]
                            {
                                new Claim(ClaimTypes.Name, model.UserId),
                                new Claim(ClaimTypes.Email, model.UserEmail),
                                new Claim(ClaimTypes.Role, RoleName),
                                new Claim("IsExternalUser", "false")
                             };

                            var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                            var encryptKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:EncryptKey"]));
                            var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                            var encryptingCredentials = new EncryptingCredentials(
   encryptKey,
   SecurityAlgorithms.Aes256KW,      
   SecurityAlgorithms.Aes256CbcHmacSha512 
);
                            var tokenHandler = new JwtSecurityTokenHandler();
                            var tokenDescriptor = new SecurityTokenDescriptor
                            {
                                Subject = new ClaimsIdentity(claims),
                                Expires = DateTime.Now.AddYears(1),
                                Issuer = _configuration["Jwt:Issuer"],
                                Audience = _configuration["Jwt:Audience"],
                                SigningCredentials = credentials,
                                EncryptingCredentials = encryptingCredentials
                            };
                            //var token = new JwtSecurityToken(
                            //    _configuration["Jwt:Issuer"],
                            //    _configuration["Jwt:Audience"],
                            //    claims,
                            //    expires: DateTime.Now.AddYears(1),
                            //    signingCredentials: credentials);

                            //var tokenString = new JwtSecurityTokenHandler().WriteToken(token);
                            var token = tokenHandler.CreateToken(tokenDescriptor);
                            var encryptedJwt = tokenHandler.WriteToken(token);


                            rEntity.Token = encryptedJwt;
                            UserSession session = new()
                            {
                                Email = model.UserEmail,
                                Username = model.UserId,
                                Token = encryptedJwt,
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
        [Route("VerifyLoginWeb")]
        public async Task<IActionResult> VerifyLoginWeb([FromForm]LoginRequest request)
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
                    LoginResponseWeb model = new();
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
                            .Where(x => x.UserId == request.UserId || x.UserEmail == request.UserId)
                            .FirstOrDefaultAsync();

                        if (getLoginDetails != null)
                        {
                            model.Id = getLoginDetails.Id;
                            model.UserRole = request.UserRole;
                            model.UserId = getLoginDetails.UserId;
                            model.Name = getLoginDetails.FirstName;
                            model.UserEmail = getLoginDetails?.UserEmail ?? string.Empty;
                            model.MobileNumber = getLoginDetails?.PhoneNumber ?? string.Empty;
                            model.ProfilePic = getLoginDetails?.ProfilePic == null
                                ? $"{hostedUrl}/Documents/Users/Images/avatar-default.jpg"
                                : $"{hostedUrl}/Documents/Users/Images/{getLoginDetails.ProfilePic}";
                            ValidUser = true;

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
                                .Where(x => x.UserEmail == request.UserId)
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
        [Authorize]
        [HttpGet("/Logout")]
        public async Task<ActionResult<ResponseData>> Logout()
        {
            ResponseData responseData = new ResponseData();
            try
            {
                var Email = User.FindFirst(ClaimTypes.Email)?.Value;
                // Get the token from the request
                var token = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");
                bool result = _tokenBlacklistService.RevokeToken(token);
                UserSession session = await _dbContext.UserSessions.FirstOrDefaultAsync(x => x.Email == Email && x.Token == token);
                if (session != null)
                {
                    session.LogoutTime = DateTime.Now;
                    _dbContext.Entry(session).State = EntityState.Modified;
                    await _dbContext.SaveChangesAsync();
                }
                if (result)
                    responseData.Message = "Logged out";
                else
                    responseData.Message = "Already Logged out";
                responseData.Token = "";
                responseData.StatusCode = 200;

                return Ok(responseData);
            }
            catch (Exception ex)
            {
                responseData.StatusCode = 500;
                responseData.Message = ex.Message.ToString();
                responseData.Token = "";
                return StatusCode(StatusCodes.Status500InternalServerError, responseData);
            }
        }
        [AllowAnonymous]
        [HttpPost]
        [Route("ValidateMailOtp")]
        public async Task<IActionResult> ValidateMailOtp(MailOtpFModel model)
        {
            ResponseData rEntity = new ResponseData();
            rEntity = await _emailService.ValidateMailOtp(model.EmailId, model.EmailOTP);
            return Ok(rEntity);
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
			int roleId = _generalService.GetRoleID("User")==0 ? _generalService.GetRoleID("Admin") : _generalService.GetRoleID("User");
			ResponseData rEntity = new ResponseData();
            try
            {
                string otpRes = "1111"; // Default OTP for non-forgot use cases

                if (request.Type == "forgot")
                {
                    var otp = await _dbContext.UsersOtps.FirstOrDefaultAsync(x => x.UserId == request.UserId && x.RoleId == roleId);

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
                    .FirstOrDefaultAsync(x => (x.UserId == request.UserId || x.UserEmail == request.UserId) && x.UserRole == roleId);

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
                    string roleName = userDetail.UserRole == 1 ? "Admin" : "User";
                    // Create JWT token
                    var claims = new[]
                    {
                new Claim(ClaimTypes.Name, userDetail.UserId),
                new Claim(ClaimTypes.Email, userDetail.UserEmail),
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
				string role = "User";
				int roleId = _generalService.GetRoleID(role);
				var userOtp = await _dbContext.UsersOtps.FirstOrDefaultAsync(x => x.UserId == request.UserId && x.RoleId == roleId);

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
						GeneratedOn = DateTime.Now,
						RoleId = roleId
					};
					await _dbContext.UsersOtps.AddAsync(userOtp);
				}

				await _dbContext.SaveChangesAsync();
				var getUser = await _dbContext.UserDetails
						.Where(x => x.UserEmail == request.UserId && x.IsActive && x.UserRole == roleId)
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
        [Route("ForgotPass")]
        public async Task<IActionResult> ForgotPass(ForgotPasswordRequest request)
        {
            string role = "User";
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
                    int roleId = _generalService.GetRoleID(role);
                    var getUser = await _dbContext.UserDetails
                        .Where(x => x.UserEmail == request.UserEmail && x.IsActive && x.UserRole == roleId)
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
                        .Where(x => (x.UserId == getUser.UserId || x.UserId == request.UserEmail) && x.RoleId==roleId)
                        .FirstOrDefaultAsync();

                    if (userOtp != null)
                    {
                        userOtp.Otp = otp.ToString();
                        userOtp.GeneratedOn = DateTime.Now;
                        userOtp.UserId = request.UserEmail;
                        _dbContext.Entry(userOtp).State = EntityState.Modified;
                    }
                    else
                    {
                        userOtp = new UsersOtp
                        {
                            Otp = otp.ToString(),
                            GeneratedOn = DateTime.Now,
                            UserId = request.UserEmail,
                            RoleId = roleId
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
        [Route("GetToken")]

        public async Task<IActionResult> GetToken([FromForm] ExternalTokenResponse model)
        {
            try
            {
                var checkUser = await _dbContext.UserDetails.FirstOrDefaultAsync(x => x.UserEmail == model.UserEmail);
                if (checkUser != null)
                {
                    var claims = new List<Claim>
                    {
           new Claim(ClaimTypes.Name, model.UserId),
           new Claim(ClaimTypes.Email, model.UserEmail),
           new Claim(ClaimTypes.Role, model.UserRole),
           new Claim("IsExternalUser", true.ToString()),
           new Claim("UserName",model.UserName.ToString())
               };
                    if (model.ChannelIds != null && model.ChannelIds.Any())
                    {
                        foreach (var id in model.ChannelIds)
                        {
                            // Each station as a separate claim
                            claims.Add(new Claim("ChannelId", id.ToString()));
                        }
                    }
                    //var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                    //var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                    //var token = new JwtSecurityToken(
                    //    _configuration["Jwt:Issuer"],
                    //    _configuration["Jwt:Audience"],
                    //    claims,
                    //    expires: DateTime.Now.AddYears(1),
                    //    signingCredentials: credentials);

                    //var Token = new JwtSecurityTokenHandler().WriteToken(token);
                    var securityKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]));
                    var encryptKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:EncryptKey"]));
                    var credentials = new SigningCredentials(securityKey, SecurityAlgorithms.HmacSha256);
                    var encryptingCredentials = new EncryptingCredentials(encryptKey,SecurityAlgorithms.Aes256KW,SecurityAlgorithms.Aes256CbcHmacSha512);
                    var tokenHandler = new JwtSecurityTokenHandler();
                    var tokenDescriptor = new SecurityTokenDescriptor
                    {
                        Subject = new ClaimsIdentity(claims),
                        Expires = DateTime.Now.AddYears(1),
                        Issuer = _configuration["Jwt:Issuer"],
                        Audience = _configuration["Jwt:Audience"],
                        SigningCredentials = credentials,
                        EncryptingCredentials = encryptingCredentials
                    };
                    var token = tokenHandler.CreateToken(tokenDescriptor);
                    var encryptedJwt = tokenHandler.WriteToken(token);
                    return Ok(encryptedJwt);
                }
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
