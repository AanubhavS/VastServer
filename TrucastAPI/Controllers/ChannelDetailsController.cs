using Azure.Core;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Newtonsoft.Json;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Text;
using System.Threading.Channels;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;
using Microsoft.AspNetCore.Components.Routing;
using System.IO;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;
using System.Collections.Generic;

//Created by Tufail
namespace TrueCastMobileAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class ChannelDetailsController : ControllerBase
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly IConfiguration _configuration;
        private readonly ErrorResponseService _errorResponseService;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly MetadataFetcher _metadataFetcher;
        private readonly ILogger<ChannelDetailsController> _logger;

        public ChannelDetailsController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, IConfiguration configuration, ErrorResponseService errorResponseService, TokenBlacklistService tokenBlacklistService, MetadataFetcher metadataFetcher, ILogger<ChannelDetailsController> logger)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _configuration = configuration;
            _errorResponseService = errorResponseService;
            _tokenBlacklistService = tokenBlacklistService;
            _metadataFetcher = metadataFetcher;
            _logger = logger;
        }



        // Helper method to get the image URL or a placeholder if not found
        private string GetImageUrl(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                // Return placeholder image URL if Logo or Banner is missing
                var placeholderUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Documents/Users/Images/avatar-default.jpg";
                return placeholderUrl;
            }

            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            return $"{baseUrl}/{fileName}";
        }
        private string GetSongUrl(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                // Return placeholder image URL if Logo or Banner is missing
                return "";
            }

            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            return $"{baseUrl}{fileName}";
        }
        // POST: Get Channel List - filter Channel By ChannelName
        [AllowAnonymous]
        [HttpPost("GetChannelDetails")]
        public async Task<ActionResult<IEnumerable<object>>> GetChannelDetails(string? channelName = null)
        {
            try
            {

                LogToFile($"Hello from GetChannelDetails");
                LogToFile($"\nReceived API request - GetChannelDetails. ChannelName: {channelName}");
                var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);
                LogToFile($"\nFirs call");
                if (!string.IsNullOrEmpty(channelName))
                {
                    channelQuery = channelQuery.Where(c => c.ChannelName.Contains(channelName));
                }

                var channelList = await channelQuery.ToListAsync();

                if (channelList == null || channelList.Count == 0)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No Channel Details found");
                    return NotFound(errorResponse);
                }

                // Create the response with proper image URLs for Logo and Banner
                var response = channelList.Select(channel => new
                {
                    ID = channel.ID,
                    ChannelName = channel.ChannelName,
                    Description = channel.Description,
                    Link = channel.Link,
                    LogoUrl = GetImageUrl(channel.Logo),
                    BannerUrl = GetImageUrl(channel.Banner),
                    YoutubeLink = string.IsNullOrEmpty(channel.YoutubeLink) ? "" : channel.YoutubeLink,
                    InstagramLink = string.IsNullOrEmpty(channel.InstagramLink) ? "" : channel.InstagramLink,
                    FacebookLink = string.IsNullOrEmpty(channel.FacebookLink) ? "" : channel.FacebookLink,
                    SnapchatLink = string.IsNullOrEmpty(channel.SnapchatLink) ? "" : channel.SnapchatLink,
                    TwitterLink = string.IsNullOrEmpty(channel.TwitterLink) ? "" : channel.TwitterLink,
                    TikTokLinin = string.IsNullOrEmpty(channel.TikTokLink) ? "" : channel.TikTokLink,
                    ArtistName = channel.ArtistName,
                    TitleName = channel.TitleName,
                    IsActive = channel.IsActive,
                    CreatedAt = channel.CreatedAt
                });

                var successResponse = new
                {
                    Status = 200,
                    Message = channelName == null ? "Channel List fetched successfully" : "Channel fetched successfully",
                    Details = response
                };
                LogToFile($"\nAfter Success");
                LogToFile($"\nBefore returning OK. Response: {JsonConvert.SerializeObject(successResponse)}");
                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                LogToFile($"Error in GetChannelDetails: {ex.Message}\nStackTrace: {ex.StackTrace}");
                _logger.LogError(ex, "Error occurred in GetChannelDetails API");
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        // POST: Get Channel List - filter Channel By ChannelName
        [Authorize]
        [HttpPost("GetChannelDetailsAuth")]
        public async Task<ActionResult<IEnumerable<object>>> GetChannelDetailsAuth(string? channelName = null)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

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

                // Fetch active channel details with optional filtering
                var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);

                if (!string.IsNullOrEmpty(channelName))
                {
                    channelQuery = channelQuery.Where(c => c.ChannelName.Contains(channelName));
                }

                var channelList = await channelQuery.ToListAsync();

                if (channelList == null || channelList.Count == 0)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No Channel Details found");
                    return NotFound(errorResponse);
                }

                // Create the response with proper image URLs for Logo and Banner
                var response = channelList.Select(channel => new
                {
                    ID = channel.ID,
                    ChannelName = channel.ChannelName,
                    Description = channel.Description,
                    Link = channel.Link,
                    LogoUrl = GetImageUrl(channel.Logo),
                    BannerUrl = GetImageUrl(channel.Banner),
                    YoutubeLink = string.IsNullOrEmpty(channel.YoutubeLink) ? "" : channel.YoutubeLink,
                    InstagramLink = string.IsNullOrEmpty(channel.InstagramLink) ? "" : channel.InstagramLink,
                    FacebookLink = string.IsNullOrEmpty(channel.FacebookLink) ? "" : channel.FacebookLink,
                    SnapchatLink = string.IsNullOrEmpty(channel.SnapchatLink) ? "" : channel.SnapchatLink,
                    TwitterLink = string.IsNullOrEmpty(channel.TwitterLink) ? "" : channel.TwitterLink,
                    TikTokLinin = string.IsNullOrEmpty(channel.TikTokLink) ? "" : channel.TikTokLink,
                    ArtistName = channel.ArtistName,
                    TitleName = channel.TitleName,
                    IsActive = channel.IsActive,
                    CreatedAt = channel.CreatedAt
                });

                var successResponse = new
                {
                    Status = 200,
                    Message = channelName == null ? "Channel List fetched successfully" : "Channel fetched successfully",
                    Details = response
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpPost("GetChannelDetailsWithScroll")]
        public async Task<ActionResult<IEnumerable<object>>> GetChannelDetailsWithScroll(string? filterItem, int pageNumber, int pageSize)
        {
            try
            {

                List<ChannelDetails> channelList = new List<ChannelDetails>();
                var isExternalUser = User.Claims
               .FirstOrDefault(c => c.Type == "IsExternalUser")?.Value == "True";

                var channelIds = User.Claims
                    .Where(c => c.Type == "ChannelId")
                    .Select(c => int.Parse(c.Value))
                    .ToList();
                var userName = User.Claims.FirstOrDefault(c => c.Type == "UserName")?.Value;
                var role = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
                if (isExternalUser)
                {
                    

                    if (channelIds.Any())
                    {
                        if (string.IsNullOrEmpty(filterItem))
                            channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true && channelIds.Contains(x.ID)).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                        else
                            channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true && channelIds.Contains(x.ID) && x.ChannelName.Contains(filterItem)).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                    }
                    else
                    {
                        if (string.IsNullOrEmpty(filterItem))
                            channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                        else
                            channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true && x.ChannelName.Contains(filterItem)).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                    }
                        var successResponse = new
                        {
                            Status = 200,
                            Message = "Channel List fetched successfully",
                            Details = channelList,
                            Role = role,
                            UserName = userName
                        };

                    return Ok(successResponse);
                }
                else
                {
                    if (string.IsNullOrEmpty(filterItem))
                        channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();
                    else
                        channelList = await _dbContext.ChannelDetails.Where(x => x.IsActive == true && x.ChannelName.Contains(filterItem)).Skip((pageNumber - 1) * pageSize).Take(pageSize).ToListAsync();

                    var successResponse = new
                    {
                        Status = 200,
                        Message = "Channel List fetched successfully",
                        Details = channelList
                    };

                    return Ok(successResponse);
                }
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        // POST: Get Channel Details by ID
        [HttpPost("GetChannelDetailById")]
        public async Task<IActionResult> GetChannelDetailById(ChannelDetailRequestViewModel request)
        {
            if (request == null || request.ID <= 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }

            try
            {
                // Fetch the channel details from the database by ID
                var channel = await _dbContext.ChannelDetails
                                    .Where(c => c.ID == request.ID && c.IsActive) // Ensure IsActive is true
                                    .FirstOrDefaultAsync();

                if (channel == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
                    return NotFound(errorResponse);
                }

                // Prepare the response with proper image URLs for Logo and Banner
                var response = new
                {
                    ID = channel.ID,
                    ChannelName = channel.ChannelName,
                    Description = channel.Description,
                    Link = channel.Link,
                    LogoUrl = GetImageUrl(channel.Logo),  // Convert image filename to URL
                    BannerUrl = GetImageUrl(channel.Banner), // Convert image filename to URL
                    PlayerLogoUrl = GetImageUrl(channel.PlayerLogo),
                    AdBannerLeftUrl = GetImageUrl(channel.AdBannerLeft),
                    AdBannerRightUrl = GetImageUrl(channel.AdBannerRight),
                    ContestBannerUrl = !string.IsNullOrEmpty(channel.ContestImage) ? GetImageUrl(channel.ContestImage) : null,
                    ContestEmail = channel.ContestEmail,
                    ContestLink = channel.ContestLink,
                    YoutubeLink = channel.YoutubeLink,
                    InstagramLink = channel.InstagramLink,
                    FacebookLink = channel.FacebookLink,
                    SnapchatLink = channel.SnapchatLink,
                    TwitterLink = channel.TwitterLink,
                    ArtistName = channel.ArtistName,
                    TitleName = channel.TitleName,
                    IsActive = channel.IsActive,
                    CreatedAt = channel.CreatedAt,
                    StreamId = channel.StreamId,
                    AdLink = channel.AdLink,
                    CallLetters = channel.Callletters,
                    TopBarColor = channel.TopBarColor,
                    FooterColor = channel.FooterColor,
                    BodyColor1 = channel.BodyColor1,
                    BodyColor2 = channel.BodyColor2,
                    ArtistBG = channel.ArtistBG,
                    AdBG = channel.AdBG,
                    AlbumFontColor = channel.AlbumFontColor,
                    ArtistFontColor = channel.ArtistFontColor,
                    ListHeadingColor = channel.ListHeadingColor,
                    ListColor = channel.ListColor,
                    TikTokLink = channel.TikTokLink,
                    PlayerBackColor = channel.PlayerBackColor,
                    PlayerAlbumColor = channel.PlayerAlbumColor,
                    PlayerArtistColor = channel.PlayerArtistColor,
                    ZipCode = channel.ZipCode,
                    TopBarIconColor = channel.TopBarIconColor,
                    RssFeedLink = channel.RssFeedLink,
                    PingId = channel.PingId,
					AppBackgroundColor = channel.AppBackgroundColor,
					RequestSongEmail = channel.RequestSongEmail

                };

                var successResponse = new
                {
                    Status = 200,
                    Message = "Channel details fetched successfully",
                    Details = response
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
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

        // POST: Create new Channel Details with Logo and Banner images
        [HttpPost("CreateChannelDetails")]
        public async Task<IActionResult> CreateChannelDetails([FromForm] ChannelDetailsViewModelAdd model)
        {
            try
            {
                // Save Logo and Banner files

                string logoPath = await SaveImage(model.Logo);
                string bannerPath = await SaveImage(model.Banner);
                string playerLogoPath = await SaveImage(model.PlayerLogo);
                string adBannerLeftPath = model.AdBannerLeft != null ? await SaveImage(model.AdBannerLeft) : "";
                string adBannerRightPath = model.AdBannerRight != null ? await SaveImage(model.AdBannerRight) : "";
                string adContestBannerPath = model.ContestBanner != null ? await SaveContestImage(model.ContestBanner) : "";
                if (model.isDeleteAddBanner)
                {
                    if (!string.IsNullOrEmpty(adBannerLeftPath))
                    {
                        string existingAdBannerRightPath = Path.Combine(_hostEnvironment.WebRootPath, adBannerRightPath);
                        if (System.IO.File.Exists(existingAdBannerRightPath))
                        {
                            System.IO.File.Delete(existingAdBannerRightPath);
                        }
                        adBannerRightPath = "";
                    }
                }
                if (model.iseDeleteContest)
                {
                    if (!string.IsNullOrEmpty(adContestBannerPath))
                    {
                        string existingAdContestBannerPath = Path.Combine(_hostEnvironment.WebRootPath, adContestBannerPath);
                        if (System.IO.File.Exists(existingAdContestBannerPath))
                        {
                            System.IO.File.Delete(existingAdContestBannerPath);
                        }
                        adContestBannerPath = "";
                    }
                }
                // Create the ChannelDetails object
                var newChannel = new ChannelDetails
                {
                    ChannelName = model.ChannelName, //Not Null
                    Description = model.Description, //Null Allowed
                    Link = model.Link, //Not Null
                    Logo = logoPath,     // Store the logo file path - Not Null
                    Banner = bannerPath,  // Store the banner file path - Not Null
                    PlayerLogo = playerLogoPath,
                    AdBannerLeft = adBannerLeftPath,
                    AdBannerRight = adBannerRightPath,
                    ContestImage = adContestBannerPath,
                    ContestEmail = model.ContestEmail,
                    ContestLink = model.ContestLink,
                    YoutubeLink = model.YoutubeLink, //Null Allowed
                    InstagramLink = model.InstagramLink, //Null Allowed
                    FacebookLink = model.FacebookLink, //Null Allowed
                    SnapchatLink = model.SnapchatLink, //Null Allowed
                    TwitterLink = model.TwitterLink, //Null Allowed
                    IsActive = true, // By default to true - Not Null
                    CreatedAt = DateTime.Now,
                    StreamId = model.StreamId,
                    AdLink = model.AdLink,
                    Callletters = model.CallLetters,
                    TopBarColor = model.TopBarColor,
                    FooterColor = model.FooterColor,
                    BodyColor1 = model.BodyColor1,
                    BodyColor2 = model.BodyColor2,
                    ArtistBG = model.ArtistBG,
                    AdBG = model.AdBG,
                    AlbumFontColor = model.AlbumFontColor,
                    ArtistFontColor = model.ArtistFontColor,
                    ListHeadingColor = model.ListHeadingColor,
                    ListColor = model.ListColor,
                    TikTokLink = model.TikTokLink,
                    PlayerArtistColor = model.PlayerArtistColor,
                    PlayerAlbumColor = model.PlayerAlbumColor,
                    PlayerBackColor = model.PlayerBackColor,
                    ZipCode = model.ZipCode,
                    TopBarIconColor = model.TopBarIconColor,
                    RssFeedLink = model.RssFeedLink,
                    PingId = model.PingId,
                    AppBackgroundColor = model.AppBackgroundColor,
                    RequestSongEmail = model.RequestSongEmail
                };

                // Add to database
                _dbContext.ChannelDetails.Add(newChannel);
                await _dbContext.SaveChangesAsync();

                // Send push notifications to users
                var activeUsers = await _dbContext.UserDeviceTokens
                                                  .Where(u => u.IsActive == true && u.IsNotification == true)
                                                  .ToListAsync();

                var notificationTitle = "New Channel Created";
                var notificationMessage = $"A new channel '{newChannel.ChannelName}' has been created.";
                string imageString = !string.IsNullOrEmpty(newChannel.Logo) ? newChannel.Logo : Path.Combine("Documents", "Users", "Images", "DefaultChannel.png");

                // Add notification to the NotificationDetails table
                var notificationDetail = new NotificationDetails
                {
                    Title = notificationTitle,
                    Message = notificationMessage,
                    CreatedAt = DateTime.Now,
                    IsActive = true,
                    Images = imageString
                };

                _dbContext.NotificationDetails.Add(notificationDetail);
                await _dbContext.SaveChangesAsync();

                // Extract all device tokens
                var fcmDeviceTokens = activeUsers.Select(u => u.FcmDeviceToken).ToList();

                // Send notifications only to valid tokens
                var firebaseService = new FirebaseMessagingService();

                var validTokens = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "StreamKast");
                var validTokens2 = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "RadioStation");
                //var firebaseService = new FirebaseMessagingService();
                //foreach (var user in activeUsers)
                //{
                //    await firebaseService.SendNotificationAsync(user.FcmDeviceToken, notificationTitle, notificationMessage);
                //}

                // Return success response
                var response = new
                {
                    Status = 200,
                    Message = "Channel created successfully",
                    Details = newChannel
                };

                return Created("", response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        // POST: Update existing Channel Details by ID
        [HttpPost("UpdateChannelDetailsById")]
        public async Task<IActionResult> UpdateChannelDetailsById([FromForm] ChannelDetailsViewModel model)
        {
            if (model == null || model.ID <= 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }
            try
            {
                // Find the existing channel by ID
                var existingChannel = await _dbContext.ChannelDetails.FindAsync(model.ID);
                if (existingChannel == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
                    return NotFound(errorResponse);
                }
                string NewsStr = "";
                if (string.IsNullOrEmpty(existingChannel.RssFeedLink))
                {
                    if (!string.IsNullOrEmpty(model.RssFeedLink))
                        NewsStr = "News feed is added to the " + existingChannel.ChannelName;
                }
                else
                {
                    if (existingChannel.RssFeedLink != model.RssFeedLink)
                        NewsStr = "News feed is updated to the " + existingChannel.ChannelName;
                }
                existingChannel.ChannelName = model.ChannelName; //Not Null
                existingChannel.Description = model.Description; //Null Allowed
                existingChannel.Link = model.Link; //Not Null
                existingChannel.YoutubeLink = model.YoutubeLink; //Null Allowed
                existingChannel.InstagramLink = model.InstagramLink; //Null Allowed
                existingChannel.FacebookLink = model.FacebookLink; //Null Allowed
                existingChannel.SnapchatLink = model.SnapchatLink; //Null Allowed
                existingChannel.TwitterLink = model.TwitterLink; //Null Allowed
                existingChannel.StreamId = model.StreamId;
                existingChannel.AdLink = model.AdLink;
                existingChannel.Callletters = model.CallLetters;
                existingChannel.ContestEmail = model.ContestEmail;
                existingChannel.ContestLink = model.ContestLink;
                existingChannel.TopBarColor = model.TopBarColor;
                existingChannel.FooterColor = model.FooterColor;
                existingChannel.BodyColor1 = model.BodyColor1;
                existingChannel.BodyColor2 = model.BodyColor2;
                existingChannel.ArtistBG = model.ArtistBG;
                existingChannel.AdBG = model.AdBG;
                existingChannel.AlbumFontColor = model.AlbumFontColor;
                existingChannel.ArtistFontColor = model.ArtistFontColor;
                existingChannel.ListHeadingColor = model.ListHeadingColor;
                existingChannel.ListColor = model.ListColor;
                existingChannel.TikTokLink = model.TikTokLink;
                existingChannel.PlayerArtistColor = model.PlayerArtistColor;
                existingChannel.PlayerAlbumColor = model.PlayerAlbumColor;
                existingChannel.PlayerBackColor = model.PlayerBackColor;
                existingChannel.ZipCode = model.ZipCode;
                existingChannel.TopBarIconColor = model.TopBarIconColor;
                existingChannel.RssFeedLink = model.RssFeedLink;
                existingChannel.PingId = model.PingId;
                existingChannel.AppBackgroundColor = model.AppBackgroundColor;
                existingChannel.RequestSongEmail = model.RequestSongEmail;
                //existingChannel.ArtistName = model.ArtistName; //by default "" Not Null
                //existingChannel.TitleName = model.TitleName; //by default "" Not Null

                // Check if a new Logo is uploaded
                if (model.Logo != null)
                {
                    // Delete the existing logo file
                    if (!string.IsNullOrEmpty(existingChannel.Logo))
                    {
                        string existingLogoPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.Logo);
                        if (System.IO.File.Exists(existingLogoPath))
                        {
                            System.IO.File.Delete(existingLogoPath);
                        }
                    }

                    // Save the new logo and update the path
                    string logoPath = await SaveImage(model.Logo);
                    existingChannel.Logo = logoPath;
                }

                // Check if a new Banner is uploaded
                if (model.Banner != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.Banner))
                    {
                        string existingBannerPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.Banner);
                        if (System.IO.File.Exists(existingBannerPath))
                        {
                            System.IO.File.Delete(existingBannerPath);
                        }
                    }

                    // Save the new banner and update the path
                    string bannerPath = await SaveImage(model.Banner);
                    existingChannel.Banner = bannerPath;
                }
                if (model.PlayerLogo != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.PlayerLogo))
                    {
                        string existingPlayerPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.PlayerLogo);
                        if (System.IO.File.Exists(existingPlayerPath))
                        {
                            System.IO.File.Delete(existingPlayerPath);
                        }
                    }

                    // Save the new banner and update the path
                    string playerPath = await SaveImage(model.PlayerLogo);
                    existingChannel.PlayerLogo = playerPath;
                }
                if (model.AdBannerLeft != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.AdBannerLeft))
                    {
                        string existingAdBannerLeftPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.AdBannerLeft);
                        if (System.IO.File.Exists(existingAdBannerLeftPath))
                        {
                            System.IO.File.Delete(existingAdBannerLeftPath);
                        }
                    }

                    // Save the new banner and update the path
                    string AdBannerLeftPath = await SaveImage(model.AdBannerLeft);
                    existingChannel.AdBannerLeft = AdBannerLeftPath;
                }
                if (model.AdBannerRight != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.AdBannerRight))
                    {
                        string existingAdBannerRightPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.AdBannerRight);
                        if (System.IO.File.Exists(existingAdBannerRightPath))
                        {
                            System.IO.File.Delete(existingAdBannerRightPath);
                        }
                    }

                    // Save the new banner and update the path
                    string AdBannerRightPath = await SaveImage(model.AdBannerRight);
                    existingChannel.AdBannerRight = AdBannerRightPath;
                }
                if (model.isDeleteAddBanner)
                {
                    if (!string.IsNullOrEmpty(existingChannel.AdBannerRight))
                    {
                        string existingAdBannerRightPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.AdBannerRight);
                        if (System.IO.File.Exists(existingAdBannerRightPath))
                        {
                            System.IO.File.Delete(existingAdBannerRightPath);
                        }
                        existingChannel.AdBannerRight = "";
                    }
                }
                if (model.AdBannerRight != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.AdBannerRight))
                    {
                        string existingAdBannerRightPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.AdBannerRight);
                        if (System.IO.File.Exists(existingAdBannerRightPath))
                        {
                            System.IO.File.Delete(existingAdBannerRightPath);
                        }
                    }

                    // Save the new banner and update the path
                    string AdBannerRightPath = await SaveImage(model.AdBannerRight);
                    existingChannel.AdBannerRight = AdBannerRightPath;
                }
                if (model.iseDeleteContest)
                {
                    if (!string.IsNullOrEmpty(existingChannel.ContestImage))
                    {
                        string existingContestBannerPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.ContestImage);
                        if (System.IO.File.Exists(existingContestBannerPath))
                        {
                            System.IO.File.Delete(existingContestBannerPath);
                        }
                        existingChannel.ContestImage = "";
                    }
                }
                if (model.ContestBanner != null)
                {
                    // Delete the existing banner file
                    if (!string.IsNullOrEmpty(existingChannel.ContestImage))
                    {
                        string existingContestBannerPath = Path.Combine(_hostEnvironment.WebRootPath, existingChannel.ContestImage);
                        if (System.IO.File.Exists(existingContestBannerPath))
                        {
                            System.IO.File.Delete(existingContestBannerPath);
                        }
                    }

                    // Save the new banner and update the path
                    string ContestBannerPath = await SaveContestImage(model.ContestBanner);
                    existingChannel.ContestImage = ContestBannerPath;
                }
                // Save changes to the database
                _dbContext.ChannelDetails.Update(existingChannel);
                await _dbContext.SaveChangesAsync();

                // Send push notifications to users about the channel update
                var activeUsers = await _dbContext.UserDeviceTokens
                                                  .Where(u => u.IsActive == true && u.IsNotification == true)
                                                  .ToListAsync();

                var notificationTitle = "Channel Updated";
                var notificationMessage = $"The channel '{existingChannel.ChannelName}' has been updated.";
                string imageString = !string.IsNullOrEmpty(existingChannel.Logo) ? existingChannel.Logo : Path.Combine("Documents", "Users", "Images", "DefaultChannel.png");
                // Add notification to the NotificationDetails table
                var notificationDetail = new NotificationDetails
                {
                    Title = notificationTitle,
                    Message = notificationMessage,
                    CreatedAt = DateTime.Now,
                    IsActive = true,
                    Images = imageString
                };

                _dbContext.NotificationDetails.Add(notificationDetail);
                await _dbContext.SaveChangesAsync();

                string notificationTitle1 = "";
                string notificationMessage1 = "";

                if (!string.IsNullOrEmpty(NewsStr))
                {
                    notificationTitle1 = "News feed Updated";
                    notificationMessage1 = NewsStr;

                    // Add notification to the NotificationDetails table
                    var notificationDetail1 = new NotificationDetails
                    {
                        Title = notificationTitle1,
                        Message = notificationMessage1,
                        CreatedAt = DateTime.Now,
                        IsActive = true,
                        Images = "Documents/Users/Images/DefaultNews.png"
                    };
                    _dbContext.NotificationDetails.Add(notificationDetail1);
                    await _dbContext.SaveChangesAsync();

                }
                // Extract all device tokens
                var fcmDeviceTokens = activeUsers.Select(u => u.FcmDeviceToken).ToList();

                // Send notifications only to valid tokens
                var firebaseService = new FirebaseMessagingService();

                var validTokens = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "StreamKast");

                var validTokens1 = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "RadioStation");
                if (!string.IsNullOrEmpty(NewsStr))
                {
                    var validTokens2 = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle1, notificationMessage1, _dbContext, "RadioStation");
                }
                //var firebaseService = new FirebaseMessagingService();
                //foreach (var user in activeUsers)
                //{
                //    await firebaseService.SendNotificationAsync(user.FcmDeviceToken, notificationTitle, notificationMessage);
                //}

                //success response
                var response = new
                {
                    Status = 200,
                    Message = "Channel updated successfully",
                    Details = existingChannel
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }



        // DELETE: Delete Channel Details by ID
        [HttpPost("DeleteChannelDetailsById")]
        public async Task<IActionResult> DeleteChannelDetailsById(ChannelDetailRequestViewModel model)
        {
            if (model == null || model.ID <= 0)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
                return BadRequest(errorResponse);
            }
            try
            {
                // Find the channel by ID
                var channel = await _dbContext.ChannelDetails.FindAsync(model.ID);
                if (channel == null)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
                    return NotFound(errorResponse);
                }

                // Set IsActive to false
                channel.IsActive = false;

                // Update the channel in the database
                _dbContext.ChannelDetails.Update(channel);
                await _dbContext.SaveChangesAsync();

                // Send push notifications to active users subscribed to the channel
                var activeUsers = await _dbContext.UserDeviceTokens
                                                  .Where(u => u.IsActive == true && u.IsNotification == true)
                                                  .ToListAsync();

                var notificationTitle = "Channel Deleted";
                var notificationMessage = $"The channel '{channel.ChannelName}' has been deleted.";
                string imageString = !string.IsNullOrEmpty(channel.Logo) ? channel.Logo : Path.Combine("Documents", "Users", "Images", "DefaultChannel.png");
                // Add notification to the NotificationDetails table
                var notificationDetail = new NotificationDetails
                {
                    Title = notificationTitle,
                    Message = notificationMessage,
                    CreatedAt = DateTime.Now,
                    IsActive = true,
                    Images = imageString
                };

                _dbContext.NotificationDetails.Add(notificationDetail);
                await _dbContext.SaveChangesAsync();

                // Extract all device tokens
                var fcmDeviceTokens = activeUsers.Select(u => u.FcmDeviceToken).ToList();

                // Send notifications only to valid tokens
                var firebaseService = new FirebaseMessagingService();

                var validTokens = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "StreamKast");
                var validTokens1 = await firebaseService.SendNotificationAsync(fcmDeviceTokens, notificationTitle, notificationMessage, _dbContext, "RadioStation");
                //await firebaseService.TestendNotificationAsync();
                //var firebaseService = new FirebaseMessagingService();
                //foreach (var user in activeUsers)
                //{
                //    await firebaseService.SendNotificationAsync(user.FcmDeviceToken, notificationTitle, notificationMessage);
                //}

                // Return success response
                var response = new
                {
                    Status = 200,
                    Message = "Channel deactivated successfully"
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [AllowAnonymous]
        [HttpPost("CreateRequestSong")]
        public async Task<IActionResult> CreateRequestSong(CreateRequestSongDto requestDto)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                //var userIdClaim = User.FindFirst(ClaimTypes.Name);

                //if (userIdClaim == null)
                //{
                //    var errorResponse = _errorResponseService.CreateErrorResponse(400, "User not authenticated");
                //    return BadRequest(errorResponse);
                //}

                //string userId = requestDto.UserID;
                string userId = "User@114";

                // Check if the account is deactivated
                //var isUserDeactivated = await _dbContext.UserDetails
                //    .Where(ud => ud.UserId == requestDto.UserID)
                //    .Select(ud => ud.IsActive)
                //    .FirstOrDefaultAsync();

                //if (isUserDeactivated == false) // Account is deactivated
                //{
                //    var deactivateResponse = new DeactivatedAccount
                //    {
                //        Status = 400,
                //        Message = "Account is deactivated"
                //    };

                //    return BadRequest(deactivateResponse);
                //}

                // Validate the foreign keys
                var channelExists = await _dbContext.ChannelDetails.AnyAsync(c => c.ID == requestDto.ChannelId);
                if (!channelExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid Channel Id");
                    return BadRequest(errorResponse);
                }

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid UserID");
                    return BadRequest(errorResponse);
                }

                if (string.IsNullOrWhiteSpace(requestDto.DeviceId))
                {
                    requestDto.DeviceId = null;
                }

                // Create the RequestSong with UserID from the token
                var requestSong = new RequestSong
                {
                    ChannelId = requestDto.ChannelId,
                    UserID = userId,
                    SongName = requestDto.SongName,
                    EmailPhone = requestDto.EmailPhone,
                    IsActive = true, //default true
                    CreatedAt = DateTime.Now,
                    //DeviceId = requestDto.DeviceId
                };

                // Create and save the RequestSong
                _dbContext.RequestSong.Add(requestSong);
                await _dbContext.SaveChangesAsync();

                // Prepare the success response
                var successResponse = new
                {
                    Status = 200,
                    Message = $"Your request for {requestSong.SongName} has been submitted. We'll notify you when it's about to play",
                    Details = new
                    {
                        ID = requestSong.ID,
                        ChannelId = requestSong.ChannelId,
                        UserID = requestSong.UserID,
                        SongName = requestSong.SongName,
                        EmailPhone = requestSong.EmailPhone,
                        IsActive = requestSong.IsActive,
                        CreatedAt = requestSong.CreatedAt,
                        //DeviceId = requestDto.DeviceId

                    }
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
        [HttpPost("CreateRequestSongAuth")]
        public async Task<IActionResult> CreateRequestSongAuth(CreateRequestSongDto requestDto)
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

                // Validate the foreign keys
                var channelExists = await _dbContext.ChannelDetails.AnyAsync(c => c.ID == requestDto.ChannelId);
                if (!channelExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid Channel Id");
                    return BadRequest(errorResponse);
                }

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid UserID");
                    return BadRequest(errorResponse);
                }

                // Create the RequestSong with UserID from the token
                var requestSong = new RequestSong
                {
                    ChannelId = requestDto.ChannelId,
                    UserID = userId, // Assign UserID from the token to the model
                    SongName = requestDto.SongName,
                    EmailPhone = requestDto.EmailPhone,
                    IsActive = true, //default true
                    CreatedAt = DateTime.Now,
                    DeviceId = requestDto.DeviceId,
                    IsAudio = false,
                    AudioUrl = ""
                };

                // Create and save the RequestSong
                _dbContext.RequestSong.Add(requestSong);
                await _dbContext.SaveChangesAsync();

                // Prepare the success response
                var successResponse = new
                {
                    Status = 200,
                    Message = $"Your request for {requestSong.SongName} has been submitted. We'll notify you when it's about to play",
                    Details = new
                    {
                        ID = requestSong.ID,
                        ChannelId = requestSong.ChannelId,
                        UserID = requestSong.UserID,
                        SongName = requestSong.SongName,
                        EmailPhone = requestSong.EmailPhone,
                        IsActive = requestSong.IsActive,
                        CreatedAt = requestSong.CreatedAt,
                        DeviceId = requestDto.DeviceId
                    }
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [AllowAnonymous]
        [HttpPost("GetRequestedSongs")]
        public async Task<IActionResult> GetRequestedSongs(GetRequestedSongsDto requestDto)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                //var userIdClaim = User.FindFirst(ClaimTypes.Name);

                //if (userIdClaim == null)
                //{
                //    var errorResponse = _errorResponseService.CreateErrorResponse(400, "User not authenticated");
                //    return BadRequest(errorResponse);
                //}

                //string userId = userIdClaim.Value; // Get the UserID from claims

                //string userId = requestDto.UserID;
                string userId = "User@114";

                // Check if the account is deactivated
                //var isUserDeactivated = await _dbContext.UserDetails
                //    .Where(ud => ud.UserId == requestDto.UserID)
                //    .Select(ud => ud.IsActive)
                //    .FirstOrDefaultAsync();

                //if (isUserDeactivated == false) // Account is deactivated
                //{
                //    var deactivateResponse = new DeactivatedAccount
                //    {
                //        Status = 400,
                //        Message = "Account is deactivated"
                //    };

                //    return BadRequest(deactivateResponse);
                //}

                // Validate UserID exists in LoginDetail table
                //var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == requestDto.UserID);
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid UserID");
                    return BadRequest(errorResponse);
                }

                // Validate that ChannelId is provided
                if (requestDto.ChannelId <= 0)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid Channel Id");
                    return BadRequest(errorResponse);
                }

                // Fetch requested songs by DeviceId
                //var deviceSongs = await _dbContext.RequestSong
                //    .Where(rs => rs.DeviceId == requestDto.DeviceId && rs.ChannelId == requestDto.ChannelId && rs.IsActive)
                //    .Select(rs => new
                //    {
                //        rs.ID,
                //        rs.ChannelId,
                //        rs.UserID,
                //        rs.SongName,
                //        rs.EmailPhone,
                //        rs.CreatedAt,
                //        ChannelName = rs.ChannelDetails.ChannelName,
                //        Banner = rs.ChannelDetails.Banner
                //        //DeviceId = rs.DeviceId
                //    })
                //    .OrderByDescending(rs => rs.CreatedAt)
                //    .ToListAsync();

                // Fetch requested songs by UserID where DeviceId is NULL
                var userSongs = await _dbContext.RequestSong
                    .Where(rs => rs.UserID == userId && rs.ChannelId == requestDto.ChannelId && rs.IsActive && rs.DeviceId == null)
                    .Select(rs => new
                    {
                        rs.ID,
                        rs.ChannelId,
                        rs.UserID,
                        rs.SongName,
                        rs.EmailPhone,
                        rs.CreatedAt,
                        ChannelName = rs.ChannelDetails.ChannelName,
                        Banner = rs.ChannelDetails.Banner
                        //DeviceId = rs.DeviceId
                    })
                    .OrderByDescending(rs => rs.CreatedAt)
                    .ToListAsync();

                // Combine both lists
                //var allRequestedSongs = deviceSongs.Concat(userSongs).ToList();

                if (!userSongs.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No requested songs found");
                    return Ok(errorResponse);
                }

                // Apply GetImageUrl in-memory after the query
                var responseDetails = userSongs.Select(rs => new
                {
                    rs.ID,
                    rs.ChannelId,
                    rs.UserID,
                    rs.SongName,
                    rs.EmailPhone,
                    rs.CreatedAt,
                    rs.ChannelName,
                    Banner = GetImageUrl(rs.Banner) // Apply URL transformation here
                                                    //rs.DeviceId
                }).ToList();

                // Prepare the success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Requested songs fetched successfully.",
                    Details = responseDetails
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
        [HttpPost("GetRequestedSongsAuth")]
        public async Task<IActionResult> GetRequestedSongsAuth(GetRequestedSongsDto requestDto)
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

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid UserID");
                    return BadRequest(errorResponse);
                }

                // Validate that ChannelId is provided
                if (requestDto.ChannelId <= 0)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid Channel Id");
                    return BadRequest(errorResponse);
                }

                // Fetch requested songs without applying GetImageUrl in the query
                var requestedSongs = await _dbContext.RequestSong
                    .Where(rs => rs.UserID == userId && rs.ChannelId == requestDto.ChannelId && rs.IsActive)
                    .Select(rs => new
                    {
                        rs.ID,
                        rs.ChannelId,
                        rs.UserID,
                        rs.SongName,
                        rs.EmailPhone,
                        rs.CreatedAt,
                        ChannelName = rs.ChannelDetails.ChannelName,
                        Banner = rs.ChannelDetails.Banner // Retrieve only the file name
                    })
                    .ToListAsync();

                if (!requestedSongs.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No requested songs found");
                    return BadRequest(errorResponse);
                }

                // Apply GetImageUrl in-memory after the query
                var responseDetails = requestedSongs.Select(rs => new
                {
                    rs.ID,
                    rs.ChannelId,
                    rs.UserID,
                    rs.SongName,
                    rs.EmailPhone,
                    rs.CreatedAt,
                    rs.ChannelName,
                    Banner = GetImageUrl(rs.Banner)
                }).ToList();

                // Prepare the success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Requested songs fetched successfully.",
                    Details = responseDetails
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }
        [HttpPost("GetRequestedSongByUserId")]
        public async Task<IActionResult> GetRequestedSongByUserId(GetRequestedSongsByUser requestDto)
        {
            try
            {

                // Check if UserID is provided in the requestDto
                if (string.IsNullOrEmpty(requestDto.UserID))
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "UserID is required");
                    return BadRequest(errorResponse);
                }

                string userId = requestDto.UserID; // Get the UserID from the request

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid UserID");
                    return BadRequest(errorResponse);
                }

                // Fetch requested songs without applying GetImageUrl in the query
                var requestedSongs = await _dbContext.RequestSong
                    .Where(rs => rs.UserID == userId && rs.IsActive)
                    .Select(rs => new
                    {
                        rs.ID,
                        rs.ChannelId,
                        rs.UserID,
                        rs.SongName,
                        rs.EmailPhone,
                        rs.CreatedAt,
                        ChannelName = rs.ChannelDetails.ChannelName,
                        Banner = rs.ChannelDetails.Banner, // Retrieve only the file name
                        rs.AudioUrl,
                        rs.IsAudio
                    })
                    .ToListAsync();

                if (!requestedSongs.Any())
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No requested songs found");
                    return BadRequest(errorResponse);
                }

                // Apply GetImageUrl in-memory after the query
                var responseDetails = requestedSongs.Select(rs => new
                {
                    rs.ID,
                    rs.ChannelId,
                    rs.UserID,
                    rs.SongName,
                    rs.EmailPhone,
                    rs.CreatedAt,
                    rs.ChannelName,
                    Banner = GetImageUrl(rs.Banner),
                    AudioUrl = GetSongUrl(rs.AudioUrl),
                    rs.IsAudio
                }).ToList();

                // Prepare the success response
                var successResponse = new
                {
                    Status = 200,
                    Message = "Requested Songs Fetched Successfully.",
                    Details = responseDetails
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }


        [HttpPost("GetRequestedSongsList")]
        public async Task<IActionResult> GetRequestedSongsList(
    [FromQuery] int pageNumber = 1,
    [FromQuery] int pageSize = 10,
    [FromQuery] string search = "")
        {
            try
            {
                var isExternalUser = User.Claims
                    .FirstOrDefault(c => c.Type == "IsExternalUser")?.Value == "True";

                var channelIds = User.Claims
                    .Where(c => c.Type == "ChannelId")
                    .Select(c => int.Parse(c.Value))
                    .ToList();

                var userName = User.Claims.FirstOrDefault(c => c.Type == "UserName")?.Value;
                var role = User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;

                if (pageNumber <= 0) pageNumber = 1;
                if (pageSize <= 0) pageSize = 10;

                // Base query
                var query = _dbContext.RequestSong
                    .Where(rs => rs.IsActive)
                    .AsQueryable();

                // External user channel restriction
                if (isExternalUser && channelIds.Any())
                {
                    query = query.Where(rs => channelIds.Contains(rs.ChannelId));
                }

                // Projection
                var projectedQuery = query.Select(rs => new
                {
                    rs.ID,
                    rs.ChannelId,
                    rs.UserID,
                    rs.SongName,
                    rs.EmailPhone,
                    rs.CreatedAt,
                    ChannelName = rs.ChannelDetails.ChannelName,
                    Banner = rs.ChannelDetails.Banner,
                    rs.AudioUrl,
                    rs.IsAudio,
                    rs.Name
                });

                // Search filter
                if (!string.IsNullOrWhiteSpace(search))
                {
                    string pattern = $"%{search}%";
                    projectedQuery = projectedQuery.Where(rs =>
                        EF.Functions.Like(rs.SongName, pattern) ||
                        EF.Functions.Like(rs.Name, pattern) ||
                        EF.Functions.Like(rs.EmailPhone, pattern) ||
                        EF.Functions.Like(rs.ChannelName, pattern)
                    );
                }

                // Total count
                var totalRecords = await projectedQuery.CountAsync();

                if (totalRecords == 0)
                {
                    var errorResponse = _errorResponseService
                        .CreateErrorResponse(200, "No requested songs found");
                    return Ok(errorResponse);
                }

                // Pagination
                var requestedSongs = await projectedQuery
                    .OrderByDescending(rs => rs.ID)
                    .Skip((pageNumber - 1) * pageSize)
                    .Take(pageSize)
                    .ToListAsync();

                // URL formatting
                var responseDetails = requestedSongs.Select(rs => new
                {
                    rs.ID,
                    rs.ChannelId,
                    rs.UserID,
                    rs.SongName,
                    rs.EmailPhone,
					CreatedAt = rs.CreatedAt.ToString("dd MMM yyyy hh:mm tt"),
					rs.ChannelName,
                    Banner = GetImageUrl(rs.Banner),
                    AudioUrl = GetSongUrl(rs.AudioUrl),
                    rs.IsAudio,
                    rs.Name
                }).OrderByDescending(x=>x.CreatedAt);

                //  SAME response shape (unchanged)
                var successResponse = new
                {
                    Status = 200,
                    Message = "Requested Songs Fetched Successfully.",
                    Pagination = new
                    {
                        PageNumber = pageNumber,
                        PageSize = pageSize,
                        TotalRecords = totalRecords,
                        TotalPages = (int)Math.Ceiling(totalRecords / (double)pageSize)
                    },
                    Details = responseDetails,
                    Role = role,
                    UserName = userName
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService
                    .CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }



        [HttpPost("FetchAndStoreMetadata")]
        public async Task<IActionResult> FetchAndStoreMetadata(MetadataViewModel model)
        {
            if (string.IsNullOrWhiteSpace(model.Url))
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(400, "Url cannot be empty");
                return BadRequest(errorResponse);
            }

            try
            {
                // Fetch metadata from headers and optionally the stream
                var metadata = await _metadataFetcher.FetchMetadataWithStreamAsync(model.Url);

                // Check if the URL already exists in the database
                var existMetadata = _dbContext.Metadata.FirstOrDefault(m => m.Url == model.Url && m.IsActive == true);

                if (existMetadata != null)
                {
                    existMetadata.Title = metadata.Title;
                    existMetadata.Artist = metadata.Artist;
                    existMetadata.Description = metadata.Description;
                    existMetadata.UpdatedAt = DateTime.Now;

                    _dbContext.Metadata.Update(existMetadata);
                }
                else
                {
                    // Save new metadata record
                    _dbContext.Metadata.Add(metadata);
                }

                await _dbContext.SaveChangesAsync();

                return Ok(new
                {
                    Status = 200,
                    Message = existMetadata != null
                              ? "Metadata fetched and updated successfully"
                              : "Metadata fetched and stored successfully",
                    Details = new
                    {
                        metadata.ID,
                        metadata.Title,
                        metadata.Description,
                        metadata.Artist,
                        metadata.Url,
                        metadata.FetchedAt,
                        metadata.UpdatedAt,
                        metadata.IsActive
                    }
                });
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }


        // POST: Get Channel List - filter Channel Dynamically as per given value
        [HttpPost("AdvancedSearchChannel")]
        public async Task<ActionResult<IEnumerable<object>>> AdvancedSearchChannel(string? fieldName = null, string? searchValue = null)
        {
            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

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

                // Fetch active channel details with dynamic filtering
                var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);

                if (!string.IsNullOrEmpty(fieldName) && !string.IsNullOrEmpty(searchValue))
                {
                    // Use reflection to dynamically filter the channel based on fieldName
                    channelQuery = channelQuery.Where(c =>
                        EF.Property<string>(c, fieldName).Contains(searchValue));
                }

                var channelList = await channelQuery.ToListAsync();

                if (channelList == null || channelList.Count == 0)
                {
                    var errorResponse = _errorResponseService.CreateErrorResponse(404, "No Channel Details found");
                    return NotFound(errorResponse);
                }

                // Create the response with proper image URLs for Logo and Banner
                var response = channelList.Select(channel => new
                {
                    ID = channel.ID,
                    ChannelName = channel.ChannelName,
                    Description = channel.Description,
                    Link = channel.Link,
                    LogoUrl = GetImageUrl(channel.Logo),
                    BannerUrl = GetImageUrl(channel.Banner),
                    YoutubeLink = channel.YoutubeLink,
                    InstagramLink = channel.InstagramLink,
                    FacebookLink = channel.FacebookLink,
                    SnapchatLink = channel.SnapchatLink,
                    TwitterLink = channel.TwitterLink,
                    ArtistName = channel.ArtistName,
                    TitleName = channel.TitleName,
                    IsActive = channel.IsActive,
                    CreatedAt = channel.CreatedAt
                });

                var successResponse = new
                {
                    Status = 200,
                    Message = string.IsNullOrEmpty(fieldName) ? "Channel List fetched successfully" : $"Channel filtered by {fieldName}",
                    Details = response
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
                return StatusCode(500, errorResponse);
            }
        }

        [HttpGet("GetChannelByUser")]
        public async Task<IActionResult> GetChannelByUser(int userId)
        {
            var currentDayName = DateTime.Now.DayOfWeek.ToString();
            var currentTime = DateTime.Now.TimeOfDay;

            var channel = await (from schedule in _dbContext.ChannelScheduler
                                 join details in _dbContext.ChannelDetails
                                 on schedule.ChannelId equals details.ID
                                 where schedule.UserId == userId &&
                                       schedule.ScheduleDayName == currentDayName &&
                                       schedule.StartTime <= currentTime &&
                                       schedule.EndTime >= currentTime
                                 select new
                                 {
                                     details.ChannelName,
                                     details.Logo,
                                     details.Link,
                                     details.ID
                                 }).FirstOrDefaultAsync();

            if (channel == null)
            {
                return NotFound(new
                {
                    StatusCode = 404,
                    Message = "No active channel found for the given user and time.",
                    Details = (object)null
                });
            }

            return Ok(new
            {
                StatusCode = 200,
                Message = "Channel details retrieved successfully.",
                Details = new
                {
                    channel.ChannelName,
                    Logo = GetImageUrl(channel.Logo), // Ensure GetImageUrl is available
                    channel.Link,
                    channel.ID
                }
            });

        }
        [HttpPost("SaveStartupAd")]
        public async Task<IActionResult> SaveStartupAd([FromForm] StartupAdViewModel model)
        {
            try
            {
                // Save uploaded image if provided
                string bannerPath = null;
                if (model.AdBanner != null)
                {
                    bannerPath = await SaveImage(model.AdBanner);
                }
                // Fetch the only record (if any)
                var existingAd = await _dbContext.StartupAds.FirstOrDefaultAsync();

                if (existingAd != null) // UPDATE CASE
                {
                    string oldBanner = existingAd.AdBanner;

                    existingAd.AdLink = model.AdLink;

                    if (!string.IsNullOrEmpty(bannerPath))
                        existingAd.AdBanner = bannerPath;

                    existingAd.IsActive = true;
                    existingAd.UpdatedAt = DateTime.Now;

                    _dbContext.StartupAds.Update(existingAd);
                    await _dbContext.SaveChangesAsync();

                    // Delete old banner if new one uploaded
                    if (!string.IsNullOrEmpty(bannerPath) &&
                        !string.IsNullOrEmpty(oldBanner) &&
                        oldBanner != bannerPath)
                    {
                        var oldFilePath = Path.Combine(_hostEnvironment.WebRootPath, oldBanner);
                        if (System.IO.File.Exists(oldFilePath))
                        {
                            System.IO.File.Delete(oldFilePath);
                        }
                    }

                    return Ok(new
                    {
                        Status = 200,
                        Message = "Startup Ad updated successfully",
                        Details = new
                        {
                            existingAd.Id,
                            existingAd.AdLink,
                            AdBannerUrl = GetImageUrl(existingAd.AdBanner),
                            existingAd.IsActive,
                            existingAd.CreatedAt,
                            existingAd.UpdatedAt
                        }
                    });
                }
                else // INSERT CASE
                {
                    var newAd = new StartupAds
                    {
                        AdLink = model.AdLink,
                        AdBanner = bannerPath,
                        IsActive = true,
                        CreatedAt = DateTime.Now,
                        UpdatedAt = DateTime.Now
                    };

                    _dbContext.StartupAds.Add(newAd);
                    await _dbContext.SaveChangesAsync();

                    return Ok(new
                    {
                        Status = 200,
                        Message = "Startup Ad created successfully",
                        Details = new
                        {
                            newAd.Id,
                            newAd.AdLink,
                            AdBannerUrl = GetImageUrl(newAd.AdBanner),
                            newAd.IsActive,
                            newAd.CreatedAt,
                            newAd.UpdatedAt
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, new
                {
                    Status = 500,
                    Message = "Internal Server Error: " + ex.Message
                });
            }
        }


        [HttpPost("DeleteStartupAdById")]
        public async Task<IActionResult> DeleteStartupAdById([FromBody] StartupAdRequestViewModel request)
        {
            if (request == null || request.ID <= 0)
            {
                var errorResponse = new
                {
                    Status = 400,
                    Message = "Invalid request",
                    Details = (object)null
                };
                return BadRequest(errorResponse);
            }

            try
            {
                var ad = await _dbContext.StartupAds
                                         .Where(x => x.Id == request.ID && x.IsActive)
                                         .FirstOrDefaultAsync();

                if (ad == null)
                {
                    var errorResponse = new
                    {
                        Status = 404,
                        Message = "Startup Ad not found",
                        Details = (object)null
                    };
                    return NotFound(errorResponse);
                }

                // Soft delete: just mark as inactive
                ad.IsActive = false;
                ad.UpdatedAt = DateTime.UtcNow;

                _dbContext.StartupAds.Update(ad);
                await _dbContext.SaveChangesAsync();

                var successResponse = new
                {
                    Status = 200,
                    Message = "Startup Ad deleted successfully",
                    Details = (object)null
                };

                return Ok(successResponse);
            }
            catch (Exception ex)
            {
                var errorResponse = new
                {
                    Status = 500,
                    Message = "Internal Server Error: " + ex.Message,
                    Details = (object)null
                };
                return StatusCode(500, errorResponse);
            }
        }
        [HttpGet("GetDefaultImageUrl")]
        public async Task<ResponseData> GetDefaultImageUrl()
        {
            ResponseData response = new ResponseData();
            var DefaultImage = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Documents/Users/Images/avatar-default.jpg";
            if (DefaultImage != null)
            {
                response.StatusCode = 200;
                response.Message = "Success";
                response.Details = DefaultImage;
            }
            else
            {
                response.StatusCode = 201;
                response.Message = "Failed";
                response.Details = "";
            }
            return response;
        }
        [HttpPost("SaveStandardRSSFeed")]
        public async Task<ResponseData> SaveStandardRSSFeed([FromForm] StandardRssFeedRequest request, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            var checkByChannel = await _dbContext.ChannelDetails.Where(x => x.ID == request.ChannelId).FirstOrDefaultAsync();

            if (checkByChannel != null)
            {

                var existingTopRssData = await _dbContext.RSSFeedData.Where(x => x.ChannelId == request.ChannelId && x.IsTopRss).FirstOrDefaultAsync();
                if (existingTopRssData == null)
                {
                    if (!string.IsNullOrEmpty(request.TopTitle) && !string.IsNullOrEmpty(request.TopFeed))
                    {
                        RSSFeedData rssFeedData = new RSSFeedData();
                        rssFeedData.ChannelId = request.ChannelId;
                        rssFeedData.Title = request.TopTitle;
                        rssFeedData.RssFeed = request.TopFeed;
                        rssFeedData.IsStandardRss = true;
                        rssFeedData.IsTopRss = true;
                        rssFeedData.IsBottomRss = false;
                        rssFeedData.IsCustomRss = false;
                        rssFeedData.CreatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Add(rssFeedData);
                        await _dbContext.SaveChangesAsync();
                    }
                }
                else
                {
                    existingTopRssData.Title = request.TopTitle;
                    existingTopRssData.RssFeed = request.TopFeed;
                    existingTopRssData.UpdatedAt = DateTime.Now;
                    existingTopRssData.IsCustomRss = false;
                    existingTopRssData.IsStandardRss = true;
                    _dbContext.RSSFeedData.Update(existingTopRssData);
                    await _dbContext.SaveChangesAsync();
                }

                if (request.isTopCustom == true)
                {
                    if (existingTopRssData == null)
                    {
                        RSSFeedData rssFeedData = new RSSFeedData();
                        rssFeedData.ChannelId = request.ChannelId;
                        rssFeedData.IsStandardRss = false;
                        rssFeedData.Title = request.TopTitle;
                        rssFeedData.IsTopRss = true;
                        rssFeedData.IsBottomRss = false;
                        rssFeedData.IsCustomRss = true;
                        rssFeedData.CreatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Add(rssFeedData);
                        await _dbContext.SaveChangesAsync();
                    }
                    else
                    {
                        existingTopRssData.IsCustomRss = true;
                        existingTopRssData.Title = request.TopTitle;
                        existingTopRssData.RssFeed = request.TopFeed;
                        existingTopRssData.IsStandardRss = false;
                        existingTopRssData.UpdatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Update(existingTopRssData);
                        await _dbContext.SaveChangesAsync();
                    }
                }


                var existingBottomRssData = await _dbContext.RSSFeedData.Where(x => x.ChannelId == request.ChannelId && x.IsBottomRss).FirstOrDefaultAsync();
                if (existingBottomRssData == null)
                {
                    if (!string.IsNullOrEmpty(request.BottomTitle) && !string.IsNullOrEmpty(request.BottomFeed))
                    {
                        RSSFeedData rssFeedData = new RSSFeedData();
                        rssFeedData.ChannelId = request.ChannelId;
                        rssFeedData.Title = request.BottomTitle;
                        rssFeedData.RssFeed = request.BottomFeed;
                        rssFeedData.IsStandardRss = true;
                        rssFeedData.IsTopRss = false;
                        rssFeedData.IsBottomRss = true;
                        rssFeedData.IsCustomRss = false;
                        rssFeedData.CreatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Add(rssFeedData);
                        await _dbContext.SaveChangesAsync();
                    }
                }
                else
                {
                    existingBottomRssData.Title = request.BottomTitle;
                    existingBottomRssData.RssFeed = request.BottomFeed;
                    existingBottomRssData.UpdatedAt = DateTime.Now;
                    existingBottomRssData.IsCustomRss = false;
                    existingBottomRssData.IsStandardRss = true;
                    _dbContext.RSSFeedData.Update(existingBottomRssData);
                    await _dbContext.SaveChangesAsync();
                }


                if (request.isBottomCustom == true)
                {

                    if (existingBottomRssData == null)
                    {
                        RSSFeedData rssFeedData = new RSSFeedData();
                        rssFeedData.ChannelId = request.ChannelId;
                        rssFeedData.IsStandardRss = false;
                        rssFeedData.Title = request.BottomTitle;
                        rssFeedData.IsTopRss = false;
                        rssFeedData.IsBottomRss = true;
                        rssFeedData.IsCustomRss = true;
                        rssFeedData.CreatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Add(rssFeedData);
                        await _dbContext.SaveChangesAsync();
                    }
                    else
                    {
                        existingBottomRssData.Title = request.BottomTitle;
                        existingBottomRssData.RssFeed = request.BottomFeed;
                        existingBottomRssData.IsCustomRss = true;
                        existingBottomRssData.IsStandardRss = false;
                        existingBottomRssData.UpdatedAt = DateTime.Now;
                        _dbContext.RSSFeedData.Update(existingBottomRssData);
                        await _dbContext.SaveChangesAsync();
                    }
                }

                response.StatusCode = 200;
                response.Message = "RSS feed saved successfully";
            }
            else
            {
                response.StatusCode = 201;
                response.Message = "Channel not found";
            }
            return response;
        }
        [HttpGet("GetStandardRssFeed")]
        public async Task<ResponseData> GetStandardRssFeed(int ChannelId, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            var checkByChannel = await _dbContext.RSSFeedData.Where(x => x.ChannelId == ChannelId).ToListAsync();
            if (checkByChannel != null)
            {
                response.StatusCode = 200;
                response.Message = "Success";
                response.Details = checkByChannel;
            }
            else
            {
                response.StatusCode = 201;
                response.Message = "Failed";
                response.Details = "";
            }
            return response;
        }
        [HttpGet("GetTitle")]
        public async Task<ResponseData> GetTitle([FromQuery] int ChannelId, [FromQuery] bool isTopRss, [FromQuery] bool isBottomRss, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            response.StatusCode = 201;
            response.Message = "Title not found";
            response.Details = "";
            var checkByChannel = await _dbContext.RSSFeedData.Where(x => x.ChannelId == ChannelId && x.IsTopRss == isTopRss && x.IsBottomRss == isBottomRss).FirstOrDefaultAsync();
            if (checkByChannel != null)
            {
                response.StatusCode = 200;
                response.Message = "Title found successfully";
                response.Details = checkByChannel.Title;
            }
            return response;
        }
        [HttpPost("SaveCustomRSSFeed")]
        public async Task<ResponseData> SaveCustomRSSFeed([FromForm] CustomRssFeedRequest request, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            var checkByChannel = await _dbContext.RSSFeedData.Where(x => x.ChannelId == request.ChannelId && x.IsTopRss == request.IsTop && x.IsBottomRss == request.IsBottom).FirstOrDefaultAsync();

            if (checkByChannel != null)
            {
                checkByChannel.IsStandardRss = false;
                checkByChannel.IsCustomRss = true;
                checkByChannel.UpdatedAt = DateTime.Now;
                _dbContext.RSSFeedData.Update(checkByChannel);
                CustomRSSFeed customRSSFeed = new CustomRSSFeed();
                customRSSFeed.ChannelId = request.ChannelId;
                customRSSFeed.RSSFeedId = checkByChannel.Id;
                customRSSFeed.Title = request.Title;
                customRSSFeed.Headline = request.Headline;
                customRSSFeed.RssDescription = request.Description;
                customRSSFeed.Link = request.Link;
                customRSSFeed.PublishedDate = request.PublishedDate;
                customRSSFeed.CreatedAt = DateTime.Now;
                if (request.Image != null)
                {
                    var imageName = request.Image.FileName;
                    var imageExtension = Path.GetExtension(imageName);
                    var imageFileName = Guid.NewGuid().ToString() + "_" + imageName;
                    var uploadFolder = Path.Combine("Documents", "Users", "RssImages");
                    var folderPath = Path.Combine(_hostEnvironment.WebRootPath, uploadFolder);
                    var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                    if (!validExtensions.Contains(imageExtension.ToLower()))
                    {
                        response.StatusCode = 201;
                        response.Message = "Invalid image format. Only .jpg, .jpeg, .png, and .webp are allowed.";
                        return response;
                    }
                    try
                    {
                        if (!Directory.Exists(folderPath))
                        {
                            Directory.CreateDirectory(folderPath);
                        }

                        var filePath = Path.Combine(folderPath, imageFileName);
                        using (var fileStream = new FileStream(filePath, FileMode.Create))
                        {
                            await request.Image.CopyToAsync(fileStream, cancellationToken);
                        }

                        customRSSFeed.RssImage = Path.Combine(uploadFolder, imageFileName).Replace("\\", "/");
                    }
                    catch (Exception ex)
                    {
                        response.StatusCode = 500;
                        response.Message = "Error saving image: " + ex.Message;
                        return response;
                    }
                    customRSSFeed.RssImage = Path.Combine(uploadFolder, imageFileName).Replace("\\", "/");
                }
                _dbContext.CustomRSSFeed.Add(customRSSFeed);
                await _dbContext.SaveChangesAsync();
                response.StatusCode = 200;
                response.Message = "RSS feed saved successfully";
                response.Details = checkByChannel.Title;
            }
            else
            {
                RSSFeedData rssFeedData = new RSSFeedData();
                rssFeedData.ChannelId = request.ChannelId;
                rssFeedData.IsCustomRss = true;
                rssFeedData.IsStandardRss = false;
                rssFeedData.IsTopRss = request.IsTop;
                rssFeedData.IsBottomRss = request.IsBottom;
                rssFeedData.CreatedAt = DateTime.Now;
                _dbContext.RSSFeedData.Add(rssFeedData);
                await _dbContext.SaveChangesAsync();
                CustomRSSFeed customRSSFeed = new CustomRSSFeed();

                customRSSFeed.ChannelId = request.ChannelId;
                customRSSFeed.RSSFeedId = rssFeedData.Id;
                customRSSFeed.Title = request.Title;
                customRSSFeed.Headline = request.Headline;
                customRSSFeed.RssDescription = request.Description;
                customRSSFeed.Link = request.Link;
                customRSSFeed.PublishedDate = request.PublishedDate;
                customRSSFeed.CreatedAt = DateTime.Now;
                if (request.Image != null)
                {
                    var imageName = request.Image.FileName;
                    var imageExtension = Path.GetExtension(imageName);
                    var imageFileName = Guid.NewGuid().ToString() + imageName;
                    var uploadFolder = Path.Combine("Documents", "Users", "RssImages");
                    var folderPath = Path.Combine(_hostEnvironment.WebRootPath, uploadFolder);
                    var validExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
                    if (!validExtensions.Contains(imageExtension.ToLower()))
                    {
                        response.StatusCode = 201;
                        response.Message = "Invalid image format. Only .jpg, .jpeg, .png, and .webp are allowed.";
                        return response;
                    }
                    if (!Directory.Exists(folderPath))
                    {
                        Directory.CreateDirectory(folderPath);
                    }
                    var filePath = Path.Combine(folderPath, imageFileName);
                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await request.Image.CopyToAsync(fileStream);
                    }
                    customRSSFeed.RssImage = Path.Combine(uploadFolder, imageFileName).Replace("\\", "/");
                }
                _dbContext.CustomRSSFeed.Add(customRSSFeed);
                await _dbContext.SaveChangesAsync();

                response.StatusCode = 200;
                response.Message = "RSS feed saved successfully";

            }
            return response;
        }
        [HttpGet("GetCustomRssFeed")]
        public async Task<ResponseData> GetCustomRssFeed(int channelId, bool isTopRss, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();

            var data = await _dbContext.RSSFeedData
                .Where(x => x.ChannelId == channelId && x.IsTopRss == isTopRss && x.IsCustomRss)
                .FirstOrDefaultAsync(cancellationToken);

            if (data == null)
            {
                response.StatusCode = 404;
                response.Message = "Record not found";
                return response;
            }

            var customRss = await _dbContext.CustomRSSFeed
                .Where(x => x.RSSFeedId == data.Id)
                .ToListAsync(cancellationToken);

            List<CustomFeedResponse> customeRssList = new List<CustomFeedResponse>();

            foreach (var item in customRss)
            {
                var responseItem = new CustomFeedResponse
                {
                    Id = item.Id,
                    RSSFeedId = item.RSSFeedId,
                    ChannelId = item.ChannelId,
                    Title = item.Title,
                    Headline = item.Headline,
                    RssDescription = item.RssDescription,
                    Link = item.Link,
                    PublishedDate = item.PublishedDate?.ToString("yyyy-MM-dd"),
                    RssImage = GetFeesImageUrl(item.RssImage)
                };

                customeRssList.Add(responseItem);
            }

            response.StatusCode = 200;
            response.Message = "Record(s) found successfully";
            response.Details = customeRssList;

            return response;
        }
        [HttpGet("GetCustomRssFeedById")]
        public async Task<ResponseData> GetCustomRssFeedById(Guid id, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            response.StatusCode = 201;
            response.Message = "Record not found";
            var data = await _dbContext.CustomRSSFeed
                .Where(x => x.Id == id)
                .FirstOrDefaultAsync(cancellationToken);
            CustomFeedResponse customRSSFeedResponse = new CustomFeedResponse();
            customRSSFeedResponse.Id = data.Id;
            customRSSFeedResponse.RSSFeedId = data.RSSFeedId;
            customRSSFeedResponse.ChannelId = data.ChannelId;
            customRSSFeedResponse.Title = data.Title;
            customRSSFeedResponse.Headline = data.Headline;
            customRSSFeedResponse.RssDescription = data.RssDescription;
            customRSSFeedResponse.Link = data.Link;
            customRSSFeedResponse.PublishedDate = data.PublishedDate?.ToString("yyyy-MM-dd");
            customRSSFeedResponse.RssImage = GetImageUrl(data.RssImage);
            if (data != null)
            {
                response.StatusCode = 200;
                response.Message = "Record found successfully";
                response.Details = customRSSFeedResponse;
            }
            return response;
        }
        [HttpPost("DeleteCustomRssFeed")]
        public async Task<ResponseData> DeleteCustomRssFeed(Guid id, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            response.StatusCode = 201;
            response.Message = "Record not found";
            var feed = await _dbContext.CustomRSSFeed.Where(x => x.Id == id).FirstOrDefaultAsync(cancellationToken);
            if (feed != null)
            {
                _dbContext.CustomRSSFeed.Remove(feed);
                await _dbContext.SaveChangesAsync();
                response.StatusCode = 200;
                response.Message = "Record deleted successfully";
            }
            return response;
        }
        [HttpPost("UpdateCustomRssFeed")]
        public async Task<ResponseData> UpdateCustomRssFeed(CustomRssFeedRequest request, CancellationToken cancellationToken)
        {
            ResponseData response = new ResponseData();
            response.StatusCode = 201;
            response.Message = "Record not found";
            var existingFeed = await _dbContext.CustomRSSFeed.Where(x => x.Id == request.Id).FirstOrDefaultAsync(cancellationToken);
            if (existingFeed != null)
            {
                existingFeed.Title = request.Title;
                existingFeed.Headline = request.Headline;
                existingFeed.RssDescription = request.Description;
                existingFeed.Link = request.Link;
                existingFeed.PublishedDate = request.PublishedDate;
                if (request.Image != null)
                {
                    if (!string.IsNullOrEmpty(existingFeed.RssImage))
                    {
                        string existingPath = Path.Combine(_hostEnvironment.WebRootPath, existingFeed.RssImage);
                        if (System.IO.File.Exists(existingPath))
                        {
                            System.IO.File.Delete(existingPath);
                        }

                    }
                    // Save new image
                    var rssFeedPath = await SaveFeedImage(request.Image);
                    existingFeed.RssImage = rssFeedPath;

                }
                _dbContext.CustomRSSFeed.Update(existingFeed);
                await _dbContext.SaveChangesAsync();
                response.StatusCode = 200;
                response.Message = "Custom RSS feed updated successfully";
            }
            return response;

        }
        private void LogToFile(string message)
        {
            try
            {
                // Get wwwroot path dynamically
                string wwwRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "logs");

                // Ensure the logs directory exists
                if (!Directory.Exists(wwwRootPath))
                {
                    Directory.CreateDirectory(wwwRootPath);
                }

                // Define the log file path
                string logFilePath = Path.Combine(wwwRootPath, "api-log.txt");

                // Append log with timestamp
                using (StreamWriter writer = new StreamWriter(logFilePath, true))
                {
                    writer.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Logging failed: {ex.Message}");
            }
        }
        private async Task<string> SaveContestImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            // Define the target folder path (Documents/Users/Images)
            string uploadFolder = Path.Combine("Documents", "Users", "ContestImages");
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
        private async Task<string> SaveFeedImage(IFormFile imageFile)
        {
            if (imageFile == null || imageFile.Length == 0)
                return null;

            string[] allowedExtensions = { ".jpg", ".jpeg", ".png", ".webp" };
            string ext = Path.GetExtension(imageFile.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(ext))
                throw new InvalidOperationException("Invalid image format. Allowed: .jpg, .jpeg, .png, .webp");

            string uploadFolder = Path.Combine("Documents", "Users", "RssImages");
            string rootPath = _hostEnvironment.WebRootPath ?? _hostEnvironment.ContentRootPath;
            string folderPath = Path.Combine(rootPath, uploadFolder);

            if (!Directory.Exists(folderPath))
                Directory.CreateDirectory(folderPath);

            string uniqueFileName = Guid.NewGuid().ToString() + ext;
            string filePath = Path.Combine(folderPath, uniqueFileName);

            using (var fileStream = new FileStream(filePath, FileMode.Create))
            {
                await imageFile.CopyToAsync(fileStream);
            }


            return Path.Combine(uploadFolder, uniqueFileName).Replace("\\", "/");
        }
        private string GetFeesImageUrl(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
            {
                // Return placeholder image URL if Logo or Banner is missing
                var placeholderUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Documents/Users/Images/rssfeedimage.webp";
                return placeholderUrl;
            }

            var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
            return $"{baseUrl}/{fileName}";
        }
        [HttpGet]
        [Route("GetTokenRole")]
        public async Task<IActionResult> GetTokenRole()
        {
            var role =  User.Claims.FirstOrDefault(c => c.Type == ClaimTypes.Role)?.Value;
            await Task.Delay(0);
            if (role != null)
            {
                return Ok(role);
            }

            return BadRequest("Role not found");

        }
    }
}
