using Azure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Threading.Channels;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace TrueCastMobileAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class RadioDashboardController : HelperController
    {
        private readonly TruCastContext _dbContext;
        private IWebHostEnvironment _hostEnvironment;
        private readonly TokenBlacklistService _tokenBlacklistService;
        private readonly IConfiguration _configuration;
        private readonly ErrorResponseService _errorResponseService;
        private readonly GeneralService _generalService;
        private readonly HttpClient _httpClient;
        private readonly FacebookService _facebookService;
        public RadioDashboardController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, ErrorResponseService errorResponseService, GeneralService generalService, HttpClient httpClient, FacebookService facebookService)
        {
            _dbContext = dbContext;
            _hostEnvironment = hostEnvironment;
            _tokenBlacklistService = tokenBlacklistService;
            _configuration = configuration;
            _errorResponseService = errorResponseService;
            _generalService = generalService;
            _httpClient = httpClient;
            _facebookService = facebookService;
        }
        [Authorize]
        [HttpPost]
        [Route("GetDashboardDetails")]
        public async Task<ResponseData> GetDashboardDetails([FromBody] DashboardRequestRadio request)
        {
            ResponseData rEntity = new ResponseData();
            List<ChannelListModel> channelsList = new List<ChannelListModel>();
            RadioDashboardResponse model = new();
            rEntity.Details = model;
            rEntity.Message = "Channel not found";
            rEntity.StatusCode = 201;
            try
            {
                // map environments to Mobile API base URL

                var userId = User.FindFirst(ClaimTypes.Name)?.Value;
                var userDetails = await _dbContext.UserDetails.Where(x => x.UserId == userId).FirstOrDefaultAsync();
                string scheme = HttpContext.Request.Scheme;
                string host = HttpContext.Request.Host.Value;
                string hostedUrl = $"{scheme}://{host}";
                string streamApi = hostedUrl.ToLower() switch
                {
                    string h when h.Contains("localhost") || h.Contains("127.0.0.1")
                        => "https://localhost:7168/",
                    //=> "https://trukastapps.augursapps.com/",
                    string h when h.Contains("trukastapps.augursapps.com")
                        => "https://trukaststreams.augursapps.com/",
                    string h when h.Contains("api.trucastserver.com")
                        => "https://pro.streamkast.co/",
                    _ => "https://trukastapps.augursapps.com/"
                };
                if (userDetails != null)
                {
                    var channelScheduler = await _dbContext.UserChannelMapping.Where(x => x.UserID == userDetails.Id && x.IsActive == true).FirstOrDefaultAsync();
                    if (channelScheduler != null)
                    {
                        var channels = await _dbContext.ChannelDetails.Where(x => x.ID == channelScheduler.ChannelID).FirstOrDefaultAsync();
                        model = new RadioDashboardResponse();
                        if (channels != null)
                        {
                            var ad = await _dbContext.StartupAds.Where(x => x.IsActive).FirstOrDefaultAsync();
                            string AdBanner = "";
                            string AdLink = "";
                            if (ad != null)
                            {
                                AdBanner = $"{hostedUrl}/{ad.AdBanner}";
                                AdLink = ad.AdLink;
                            }
                            model.ChannelId = channels.ID;
                            model.UserName = userDetails.FirstName;
                            model.ChannelName = channels.ChannelName;
                            model.Link = channels.Link;
                            model.Logo = $"{hostedUrl}/{channels.Logo}" ?? "";
                            model.Banner = $"{hostedUrl}/{channels.Banner}"?? "";
                            model.AdBanner = AdBanner;
                            model.AdLink = AdLink;
                            model.StreamId = channels.StreamId ?? 0;
                            model.PlayerBackColor = channels.PlayerBackColor;
                            model.PlayerAlbumColor = channels.PlayerAlbumColor;
                            model.PlayerArtistColor = channels.PlayerArtistColor;
							if (!string.IsNullOrEmpty(channels.MountPoint))
							{
								model.PlayedSongs = await _generalService.GetTracksDetails(streamApi, channels.MountPoint, model.Logo, 2);
							}
							else
							{
								model.PlayedSongs = new();
							}
							//if (!string.IsNullOrEmpty(channels.RssFeedLink))
							//{
							//    model.RssFeedItems = await _generalService.GetRssFeedItemsAsync(channels.RssFeedLink);
							//}
							//else
							//{
							//    model.RssFeedItems = new();
							//}
							if (!string.IsNullOrEmpty(channels.MountPoint))
                            {

                            }
                            var rssItems = await _dbContext.RSSFeedData.Where(x => x.ChannelId == channels.ID).ToListAsync();
                            if (rssItems != null && rssItems.Count > 0)
                            {
                                foreach (var item in rssItems)
                                {
                                    if (item.IsStandardRss == true && item.IsTopRss)
                                    {
                                        model.TopRssFeedTitle = item.Title ?? string.Empty;
                                        model.TopRssFeedId= item.Id;
                                        model.TopRssFeedItems = await _generalService.GetRssFeedItemsAsync(item.RssFeed);
                                    }
                                    else if (item.IsStandardRss == true && item.IsBottomRss)
                                    {
                                        model.BottomRssFeedTitle = item.Title?? string.Empty;
                                        model.BottomRssFeedId = item.Id;
                                        model.BottomRssFeedItems = await _generalService.GetRssFeedItemsAsync(item.RssFeed);
                                    }
                                    else if (item.IsCustomRss == true && item.IsTopRss)
                                    {
                                        model.TopRssFeedId = item.Id;
                                        model.TopRssFeedTitle = item.Title ?? string.Empty;
                                        model.TopRssFeedItems = await _generalService.GetCustomRssFeedItemsAsync(item.Id, hostedUrl);
                                    }
                                    else if (item.IsCustomRss == true && item.IsBottomRss)
                                    {
                                        model.BottomRssFeedId = item.Id;
                                        model.BottomRssFeedTitle = item.Title?? string.Empty;
                                        model.BottomRssFeedItems = await _generalService.GetCustomRssFeedItemsAsync(item.Id, hostedUrl);
                                    }
                                }
                            }
                            model.VideoUrls = new();
                            if (!string.IsNullOrEmpty(channels.MountPoint))
                            {
                                var vUrls = await _generalService.GetVideoUrls(streamApi, channels.MountPoint, channels.ID);
                                if (vUrls != null && vUrls.Count > 0)
                                    model.VideoUrls = vUrls;
                            }
                            if (!string.IsNullOrEmpty(request.FcmDeviceToken) && !string.IsNullOrEmpty(request.DeviceType))
                            {
                                var hasFcmDeviceToken = await _dbContext.UserDeviceTokens
                                    .FirstOrDefaultAsync(udt => udt.UserID == userId && udt.FcmDeviceToken == request.FcmDeviceToken && udt.DeviceType == request.DeviceType);


                                if (hasFcmDeviceToken == null)
                                {
                                    UserDeviceTokens userDeviceToken = new UserDeviceTokens();
                                    userDeviceToken.UserID = userId;
                                    userDeviceToken.FcmDeviceToken = request.FcmDeviceToken;
                                    userDeviceToken.DeviceType = request.DeviceType;
                                    userDeviceToken.IsActive = true;
                                    await _dbContext.UserDeviceTokens.AddAsync(userDeviceToken);
                                    await _dbContext.SaveChangesAsync();
                                }
                                else if (hasFcmDeviceToken.IsActive == false)
                                {
                                    hasFcmDeviceToken.IsActive = true;
                                    _dbContext.UserDeviceTokens.Update(hasFcmDeviceToken);
                                    await _dbContext.SaveChangesAsync();
                                }
                            }
                            rEntity.Details = model;
                            rEntity.Message = "Channel fetch successfully";
                            rEntity.StatusCode = 200;

                        }
                        else
                        {
                            var ad = await _dbContext.StartupAds.Where(x => x.IsActive).FirstOrDefaultAsync();
                            string AdBanner = "";
                            string AdLink = "";
                            if (ad != null)
                            {
                                AdBanner = $"{hostedUrl}/{ad.AdBanner}";
                                AdLink = ad.AdLink;
                                var Admodel = new
                                {
                                    AdBanner = AdBanner,
                                    AdLink = AdLink
                                };
                                rEntity.Details = Admodel;
                                rEntity.Message = "Ads fetch successfully";
                                rEntity.StatusCode = 204;
                            }


                        }
                        if (!string.IsNullOrEmpty(request.FcmDeviceToken) && !string.IsNullOrEmpty(request.DeviceType))
                        {
                            var hasFcmDeviceToken = await _dbContext.UserDeviceTokens
                                .FirstOrDefaultAsync(udt => udt.UserID == userId && udt.FcmDeviceToken == request.FcmDeviceToken && udt.DeviceType == request.DeviceType);


                            if (hasFcmDeviceToken == null)
                            {
                                UserDeviceTokens userDeviceToken = new UserDeviceTokens();
                                userDeviceToken.UserID = userId;
                                userDeviceToken.FcmDeviceToken = request.FcmDeviceToken;
                                userDeviceToken.DeviceType = request.DeviceType;
                                userDeviceToken.IsActive = true;
                                await _dbContext.UserDeviceTokens.AddAsync(userDeviceToken);
                                await _dbContext.SaveChangesAsync();
                            }
                            else if (hasFcmDeviceToken.IsActive == false)
                            {
                                hasFcmDeviceToken.IsActive = true;
                                _dbContext.UserDeviceTokens.Update(hasFcmDeviceToken);
                                await _dbContext.SaveChangesAsync();
                            }
                        }
                    }
                }
            }

            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return rEntity;
            }
            return rEntity;

        }
		[Authorize]
		[HttpPost("GetTracks")]
		public async Task<ResponseData> GetTracks([FromBody] StreamTrack model)
		{
			string scheme = HttpContext.Request.Scheme;
			string host = HttpContext.Request.Host.Value;
			string hostedUrl = $"{scheme}://{host}";
			string streamApi = hostedUrl.ToLower() switch
			{
				string h when h.Contains("localhost") || h.Contains("127.0.0.1")
					=> "https://localhost:7168/",
				//=> "https://trukastapps.augursapps.com/",
				string h when h.Contains("trukastapps.augursapps.com")
					=> "https://trukaststreams.augursapps.com/",
				string h when h.Contains("api.trucastserver.com")
					=> "https://pro.streamkast.co/",
				_ => "https://trukastapps.augursapps.com/"
			};
			ResponseData rEntity = new ResponseData();
			try
			{
				ChannelDetails details = await _dbContext.ChannelDetails.FirstOrDefaultAsync(c => c.ID == model.StreamId);
				//                List<PlayedSong> response = new List<PlayedSong>();
				if (details != null && !string.IsNullOrEmpty(details.MountPoint))
				{
					List<PlayedSong> response = await _generalService.GetTracksDetails(streamApi, details.MountPoint, model.Logo, 10);
					if (response.Count > 0)
					{
						rEntity.Details = response;
						rEntity.Message = "Tracks fetch successfully";
						rEntity.StatusCode = 200;
					}
					else
					{
						rEntity.Details = new List<PlayedSong>();
						rEntity.Message = "Tracks not found";
						rEntity.StatusCode = 201;
					}
				}

				else
				{
					rEntity.Details = new List<PlayedSong>();
					rEntity.Message = "Tracks not found";
					rEntity.StatusCode = 201;
				}
			}
			catch (Exception ex)
			{
				rEntity.Details = new List<PlayedSong>();
				rEntity.Message = ex.Message;
				rEntity.StatusCode = 500;
			}
			return rEntity;
		}
		[Authorize]
        [HttpPost("GetRssFeedItems")]
        public async Task<ResponseDataContest> GetRssFeedItems([FromBody] SingleGuidRequest model)
        {
            ResponseDataContest rEntity = new ResponseDataContest();
            List<RssItem> rssItems = new List<RssItem>();
            rEntity.ContestImage = "";
            rEntity.ContestLink = "";
            rEntity.Details = rssItems;
            rEntity.Message = "No Feed Items Found";
            rEntity.StatusCode = 201;

            try
            {
                RSSFeedData rssfeed = await _dbContext.RSSFeedData.Where(x => x.Id == model.RssFeedId).FirstOrDefaultAsync();
                if (rssfeed!=null)
                {
                    ChannelDetails channelDetails = await _dbContext.ChannelDetails.Where(x => x.ID == rssfeed.ChannelId).FirstOrDefaultAsync();
                    //                List<PlayedSong> response = new List<PlayedSong>();
                    if (channelDetails != null)
                    {
                        //if (!string.IsNullOrEmpty(channelDetails.RssFeedLink))
                        //    rssItems = await _generalService.GetRssFeedItemsAsync(channelDetails.RssFeedLink);
                        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";

                        if (rssfeed != null)
                        {

                            if (rssfeed.IsStandardRss == true)
                            {
                                rssItems = await _generalService.GetRssFeedItemsAsync(rssfeed.RssFeed);
                            }
                            else if (rssfeed.IsCustomRss == true)
                            {
                                rssItems = await _generalService.GetCustomRssFeedItemsAsync(rssfeed.Id, baseUrl);
                            }
                        }
                        if (rssItems != null && rssItems.Count > 0)
                            rEntity.Details = rssItems;

                        if (!string.IsNullOrEmpty(channelDetails.ContestImage) && !string.IsNullOrEmpty(channelDetails.ContestLink))
                        {
                            string scheme = HttpContext.Request.Scheme;
                            string host = HttpContext.Request.Host.Value;
                            string hostedUrl = $"{scheme}://{host}";
                            rEntity.ContestImage = $"{hostedUrl}/{channelDetails.ContestImage}";
                            rEntity.ContestLink = channelDetails.ContestLink;
                        }
                        rEntity.Message = "Rss feeds fetch successfully";
                        rEntity.StatusCode = 200;

                    } 
                }
            }
            catch (Exception ex)
            {
                rEntity.Details = new List<RssItem>();
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
            }
            return rEntity;
        }

        //[Authorize]
        //[HttpGet("top-posts")]
        //public async Task<IActionResult> GetTopPosts([FromQuery] string pageUrl)
        //{
        //    var result = await _facebookService.GetTop8PostsFromPageUrlAsync(pageUrl);
        //    return Content(result, "application/json");
        //}
        [Authorize]
        [HttpPost]
        [Route("GetDashboardChannelDetails")]
        public async Task<ResponseData> GetDashboardChannelDetails([FromBody] SingleIntRequest request)
        {
            ResponseData rEntity = new ResponseData();
            WeatherChannelResult model = new WeatherChannelResult();
            rEntity.Details = model;
            rEntity.Message = "Channel not found";
            rEntity.StatusCode = 201;
            try
            {
                var channels = await _dbContext.ChannelDetails.Where(x => x.ID == request.Id).FirstOrDefaultAsync();
                string scheme = HttpContext.Request.Scheme;
                string host = HttpContext.Request.Host.Value;
                string hostedUrl = $"{scheme}://{host}";
				string streamApi = hostedUrl.ToLower() switch
				{
					string h when h.Contains("localhost") || h.Contains("127.0.0.1")
						=> "https://localhost:7168/",
					//=> "https://trukastapps.augursapps.com/",
					string h when h.Contains("trukastapps.augursapps.com")
						=> "https://trukaststreams.augursapps.com/",
					string h when h.Contains("api.trucastserver.com")
						=> "https://pro.streamkast.co/",
					_ => "https://trukastapps.augursapps.com/"
				};
				model = new WeatherChannelResult();
                if (channels != null)
                {
                    model.ChannelId = channels.ID;
                    model.ChannelName = channels.ChannelName;
                    model.Link = channels.Link;
                    model.StreamId = channels.StreamId ?? 0;
                    model.Logo = $"{hostedUrl}/{channels.Logo}";
                    model.Banner = $"{hostedUrl}/{channels.Banner}";
                    model.YoutubeLink = channels.YoutubeLink;
                    model.InstagramLink = channels.InstagramLink;
                    model.FacebookLink = channels.FacebookLink;
                    model.SnapchatLink = channels.SnapchatLink;
                    model.TwitterLink = channels.TwitterLink;
                    model.TikTokLink = channels.TikTokLink;
                    WeatherResult result = await _generalService.GetWeatherByZipAsync(channels.ZipCode);
                    model.Day = result.Day;
                    model.Date = result.Date;
                    model.Temperature = result.TemperatureF != null ? result.TemperatureF.ToString() : "";
                    model.IconUrl = !string.IsNullOrEmpty(result.IconUrl) ? result.IconUrl : $"{hostedUrl}/Documents/Users/Images/sun.png"; ;
                    model.Description = result.Description;
                    model.AdBanner = !string.IsNullOrEmpty(channels.AdBannerRight) ? $"{hostedUrl}/{channels.AdBannerRight}":"";
				    model.AdLink = channels.AdLink;
                    model.PlayerAlbumColor = channels.PlayerAlbumColor;
                    model.PlayerBackColor = channels.PlayerBackColor;
                    model.PlayerArtistColor = channels.PlayerArtistColor;
					model.VideoUrls = new();
					if (!string.IsNullOrEmpty(channels.MountPoint))
					{
						var vUrls = await _generalService.GetVideoUrls(streamApi, channels.MountPoint, channels.ID);
						if (vUrls != null && vUrls.Count > 0)
							model.VideoUrls = vUrls;
					}
				}
                rEntity.Details = model;
                rEntity.Message = "Channel fetch successfully";
                rEntity.StatusCode = 200;




            }

            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return rEntity;
            }
            return rEntity;

        }
        [Authorize]
        [HttpPost]
        [Route("SaveRequestSong")]
        public async Task<ResponseData> SaveRequestSong([FromBody] RequestedSongsRadioDto request)
        {
            ResponseData rEntity = new ResponseData();
            rEntity.Details = "";
            rEntity.Message = "Song request is not created. Please try again.";
            rEntity.StatusCode = 201;

            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    rEntity.Message = "User not found. Please try login again.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                string userId = userIdClaim.Value; // Get the UserID from claims

                // Check if the account is deactivated
                var isUserDeactivated = await _dbContext.UserDetails
                    .Where(ud => ud.UserId == userId && ud.UserRole == 3)
                    .FirstOrDefaultAsync();

                if (isUserDeactivated == null) // Account is deactivated
                {
                    rEntity.Message = "User not found.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }
                if (isUserDeactivated != null && isUserDeactivated.IsActive == false) // Account is deactivated
                {
                    rEntity.Message = "Account is deactivated.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                // Validate the foreign keys
                var channelExists = await _dbContext.ChannelDetails.AnyAsync(c => c.ID == request.ChannelId);
                if (!channelExists)
                {
                    rEntity.Message = "Invalid channel.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    rEntity.Message = "Invalid User.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                // Create the RequestSong with UserID from the token
                var requestSong = new RequestSong
                {
                    ChannelId = request.ChannelId,
                    UserID = userId, // Assign UserID from the token to the model
                    SongName = request.SongName,
                    EmailPhone = string.IsNullOrEmpty(request.Email) ? isUserDeactivated.UserEmail : request.Email,
                    IsActive = true, //default true
                    CreatedAt = DateTime.Now,
                    DeviceId = request.DeviceId,
                    IsAudio = false,
                    AudioUrl = "",
                    Name = string.IsNullOrEmpty(request.Name) ? isUserDeactivated.FirstName : request.Name,
                    Message = "",
                    Phone = request.Phone,

                };

                // Create and save the RequestSong
                _dbContext.RequestSong.Add(requestSong);
                await _dbContext.SaveChangesAsync();

                // Prepare the success response
                rEntity.StatusCode = 200;
                rEntity.Message = $"Your request for {requestSong.SongName} has been submitted. We'll notify you when it's about to play";
                rEntity.Details = new
                {
                    ID = requestSong.ID,
                    ChannelId = requestSong.ChannelId,
                    UserID = requestSong.UserID,
                    SongName = requestSong.SongName,
                    EmailPhone = requestSong.EmailPhone,
                    IsActive = requestSong.IsActive,
                    CreatedAt = requestSong.CreatedAt,
                    DeviceId = request.DeviceId
                }
            ;

                return rEntity;
            }
            catch (Exception ex)
            {
                rEntity.StatusCode = 200;
                rEntity.Message = ex.Message;
                return rEntity;
            }

        }
        [Authorize]
        [HttpPost]
        [Route("SaveRequestSongAudio")]
        public async Task<ResponseData> SaveRequestSongAudio([FromForm] AudioSongRequest request)
        {
            ResponseData rEntity = new ResponseData();
            rEntity.Details = "";
            rEntity.Message = "Song request is not created. Please try again.";
            rEntity.StatusCode = 201;

            try
            {
                // Extract the UserID from the JWT token claims
                var userIdClaim = User.FindFirst(ClaimTypes.Name);

                if (userIdClaim == null)
                {
                    rEntity.Message = "User not found. Please try login again.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                string userId = userIdClaim.Value; // Get the UserID from claims

                // Check if the account is deactivated
                var isUserDeactivated = await _dbContext.UserDetails
                    .Where(ud => ud.UserId == userId && ud.UserRole == 3)
                    .FirstOrDefaultAsync();

                if (isUserDeactivated == null) // Account is deactivated
                {
                    rEntity.Message = "User not found.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }
                if (isUserDeactivated != null && isUserDeactivated.IsActive == false) // Account is deactivated
                {
                    rEntity.Message = "Account is deactivated.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                // Validate the foreign keys
                var channelExists = await _dbContext.ChannelDetails.AnyAsync(c => c.ID == request.ChannelId);
                if (!channelExists)
                {
                    rEntity.Message = "Invalid channel.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }

                // Validate UserID exists in LoginDetail table
                var userExists = await _dbContext.LoginDetails.AnyAsync(u => u.UserId == userId);
                if (!userExists)
                {
                    rEntity.Message = "Invalid User.";
                    rEntity.StatusCode = 400;
                    return rEntity;
                }
                var (audioPath, fileName) = await SaveAudioFile(request.Song);
                if (fileName == "Error")
                {
                    rEntity.Message = audioPath; // audioPath contains the error message
                    rEntity.StatusCode = 400;
                    return rEntity;
                }
                // Create the RequestSong with UserID from the token
                var requestSong = new RequestSong
                {
                    ChannelId = request.ChannelId,
                    UserID = userId, // Assign UserID from the token to the model
                    SongName = Path.GetFileNameWithoutExtension(request.Song.FileName),
                    EmailPhone = isUserDeactivated.UserEmail,
                    IsActive = true, //default true
                    CreatedAt = DateTime.Now,
                    DeviceId = request.DeviceId,
                    IsAudio = true,
                    AudioUrl = audioPath,
                    Name = isUserDeactivated.FirstName,
                    Message = "",
                    Phone = isUserDeactivated.PhoneNumber,

                };

                // Create and save the RequestSong
                _dbContext.RequestSong.Add(requestSong);
                await _dbContext.SaveChangesAsync();

                // Prepare the success response
                rEntity.StatusCode = 200;
                rEntity.Message = $"Your request for {requestSong.SongName} has been submitted. We'll notify you when it's about to play";
                rEntity.Details = new
                {
                    ID = requestSong.ID,
                    ChannelId = requestSong.ChannelId,
                    UserID = requestSong.UserID,
                    SongName = requestSong.SongName,
                    EmailPhone = requestSong.EmailPhone,
                    IsActive = requestSong.IsActive,
                    CreatedAt = requestSong.CreatedAt,
                    audioPath = requestSong.AudioUrl
                    //   DeviceId = request.DeviceId
                }
            ;

                return rEntity;
            }
            catch (Exception ex)
            {
                rEntity.StatusCode = 200;
                rEntity.Message = ex.Message;
                return rEntity;
            }

        }
        private async Task<(string relativePath, string fileName)> SaveAudioFile(IFormFile audioFile)
        {
            try
            {
                if (audioFile == null || audioFile.Length == 0)
                    return ("Audio file is invalid", "Error");

                // Only allow valid audio formats
                var allowedExtensions = new[] {
    ".mp3",   // MPEG Layer 3 Audio
    ".wav",   // Waveform Audio
    ".aac",   // Advanced Audio Coding
    ".ogg",   // Ogg Vorbis
    ".flac",  // Free Lossless Audio Codec
    ".m4a",   // MPEG-4 Audio
    ".wma",   // Windows Media Audio
    ".aiff",  // Audio Interchange File Format
    ".alac",  // Apple Lossless Audio Codec
    ".amr",   // Adaptive Multi-Rate Audio
    ".opus",  // Opus Audio Codec
    ".mid",   // MIDI (Musical Instrument Digital Interface)
    ".midi",  // Alternate MIDI extension
    ".mp2",   // MPEG Layer 2 Audio
    ".ra",    // RealAudio
    ".3ga",   // 3GPP Audio
    ".tta",   // True Audio
    ".ac3",   // Dolby Digital Audio
    ".dsd",   // Direct Stream Digital
    ".pcm" ,   // Pulse Code Modulation
    ".caf",   // Core Audio Format
};
                var extension = Path.GetExtension(audioFile.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                    return ("Not a valid audio file", "Error");

                // Define the upload folder: wwwroot/Documents/User/RequestedSong
                string uploadFolder = Path.Combine("Documents", "Users", "RequestedSong");
                string folderPath = Path.Combine(_hostEnvironment.WebRootPath, uploadFolder);

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                // Generate unique file name
                string uniqueFileName = Guid.NewGuid().ToString() + extension;
                string filePath = Path.Combine(folderPath, uniqueFileName);

                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await audioFile.CopyToAsync(fileStream);
                }

                string relativePath = Path.Combine(uploadFolder, uniqueFileName).Replace("\\", "/");
                return ("/" + relativePath, uniqueFileName);
            }
            catch (Exception ex)
            {
                return (ex.Message, "Error"); // In case of any error, return empty strings
            }
        }
        [Authorize]
        [HttpGet("GetChannelList")]
        public async Task<ActionResult<IEnumerable<object>>> GetChannelList()
        {
            try
            {

                var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);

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
                    StatusCode = 200,
                    Message = "Channel List fetched successfully",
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
        [Authorize]
        [HttpPost]
        [Route("GetChannelDetailsById")]
        public async Task<ResponseData> GetChannelDetailsById([FromBody] SingleIntRequest request)
        {
            ResponseData rEntity = new ResponseData();
            WeatherChannelResult model = new WeatherChannelResult();
            rEntity.Details = model;
            rEntity.Message = "Channel not found";
            rEntity.StatusCode = 201;
            try
            {
                var channels = await _dbContext.ChannelDetails.Where(x => x.ID == request.Id).FirstOrDefaultAsync();
                string scheme = HttpContext.Request.Scheme;
                string host = HttpContext.Request.Host.Value;
                string hostedUrl = $"{scheme}://{host}";
				
				string streamApi = hostedUrl.ToLower() switch
				{
					string h when h.Contains("localhost") || h.Contains("127.0.0.1")
						=> "https://localhost:7168/",
					//=> "https://trukastapps.augursapps.com/",
					string h when h.Contains("trukastapps.augursapps.com")
						=> "https://trukaststreams.augursapps.com/",
					string h when h.Contains("api.trucastserver.com")
						=> "https://pro.streamkast.co/",
					_ => "https://trukastapps.augursapps.com/"
				};
				model = new WeatherChannelResult();
                if (channels != null)
                {
                    model.ChannelId = channels.ID;
                    model.ChannelName = channels.ChannelName;
                    model.Link = channels.Link;
                    model.StreamId = channels.StreamId ?? 0;
                    model.Logo = $"{hostedUrl}/{channels.Logo}";
                    model.Banner = $"{hostedUrl}/{channels.Banner}";
                    model.YoutubeLink = channels.YoutubeLink;
                    model.InstagramLink = channels.InstagramLink;
                    model.FacebookLink = channels.FacebookLink;
                    model.SnapchatLink = channels.SnapchatLink;
                    model.TwitterLink = channels.TwitterLink;
                    model.TikTokLink = channels.TikTokLink;
                    WeatherResult result = await _generalService.GetWeatherByZipAsync(channels.ZipCode);
                    model.Day = result.Day;
                    model.Date = result.Date;
                    model.Temperature = result.TemperatureF != null ? result.TemperatureF.ToString() : "";
                    model.IconUrl = !string.IsNullOrEmpty(result.IconUrl) ? result.IconUrl : $"{hostedUrl}/Documents/Users/Images/sun.png"; ;
                    model.Description = result.Description;
                    model.PlayerBackColor = channels.PlayerBackColor;
                    model.PlayerAlbumColor = channels.PlayerAlbumColor;
                    model.PlayerArtistColor = channels.PlayerArtistColor;
                    model.AdBanner = !string.IsNullOrEmpty(channels.AdBannerRight) ? $"{hostedUrl}/{channels.AdBannerRight}" : "";
                    model.AdLink = !string.IsNullOrEmpty(channels.AdLink) ? channels.AdLink : "";
					model.VideoUrls = new();
					if (!string.IsNullOrEmpty(channels.MountPoint))
                    {
                        var vUrls = await _generalService.GetVideoUrls(streamApi, channels.MountPoint, channels.ID);
                        if(vUrls != null && vUrls.Count > 0)
                            model.VideoUrls = vUrls;
                    } 
                    
				}
                rEntity.Details = model;
                rEntity.Message = "Channel fetch successfully";
                rEntity.StatusCode = 200;




            }

            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return rEntity;
            }
            return rEntity;

        }
        [Authorize]
        [HttpPost]
        [Route("GetChannelTrackById")]
        public async Task<ResponseData> GetChannelTrackById([FromBody] SingleIntRequest request)
        {
            ResponseData rEntity = new ResponseData();
            TrackModel model = new TrackModel();
            rEntity.Details = model;
            rEntity.Message = "Channel not found";
            rEntity.StatusCode = 201;
			string scheme = HttpContext.Request.Scheme;
			string host = HttpContext.Request.Host.Value;
			string hostedUrl = $"{scheme}://{host}";

			string streamApi = hostedUrl.ToLower() switch
			{
				string h when h.Contains("localhost") || h.Contains("127.0.0.1")
					=> "https://localhost:7168/",
				//=> "https://trukastapps.augursapps.com/",
				string h when h.Contains("trukastapps.augursapps.com")
					=> "https://trukaststreams.augursapps.com/",
				string h when h.Contains("api.trucastserver.com")
					=> "https://pro.streamkast.co/",
				_ => "https://trukastapps.augursapps.com/"
			};

			try
			{
                var channels = await _dbContext.ChannelDetails.Where(x => x.ID == request.Id).FirstOrDefaultAsync();
               
                List<PlayedSong> response = new List<PlayedSong>();
                if (channels != null)
                {
                    model.Id = channels.ID;
                    model.Logo = $"{hostedUrl}/{channels.Logo}";
                    model.Banner = $"{hostedUrl}/{channels.Banner}";
                    model.ChannelName = channels.ChannelName;
                    model.Link = channels.Link;
                    if (!string.IsNullOrEmpty(channels.MountPoint))
                        response = await _generalService.GetTracksDetails(streamApi, channels.MountPoint, model.Logo, 10);
                    model.PlayedSongs = response;
                    rEntity.Details = model;
                    rEntity.Message = "Channel fetch successfully";
                    rEntity.StatusCode = 200;

                }






            }

            catch (Exception ex)
            {
                rEntity.Message = ex.Message;
                rEntity.StatusCode = 500;
                return rEntity;
            }
            return rEntity;

        }
        //[HttpGet("{zipcode}")]
        //public async Task<IActionResult> GetRawWeather()
        //{

        //	string url = $"https://api.openweathermap.org/data/2.5/weather?zip=75038,us&units=metric&appid=29e966db3191834ca5b222ca6910b0b6";

        //	try
        //	{
        //		var response = await _httpClient.GetAsync(url);
        //		response.EnsureSuccessStatusCode();

        //		string json = await response.Content.ReadAsStringAsync();

        //		// Return the raw JSON string as application/json
        //		return Content(json, "application/json");
        //	}
        //	catch (HttpRequestException ex)
        //	{
        //		return StatusCode(502, new { error = "Failed to fetch data from OpenWeatherMap.", details = ex.Message });
        //	}
        //}

    }
}