using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json;
using System.Text.RegularExpressions;
using System.Text;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.Services;
using TrueCastMobileAPI.ViewModel;
using System.Net.Http;
using Microsoft.AspNetCore.Components.Routing;
using System.IO;
using System.Globalization;
using Microsoft.SqlServer.Server;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Threading;
using System.Threading.Channels;
using System.Net.Security;
using System.Security.Cryptography;
using System;
using Azure.Core;
using Microsoft.IdentityModel.Tokens;

namespace TrueCastMobileAPI.Controllers
{
	//_configuration["NodePing:apiKey"],
	[Route("api/[controller]")]
	[ApiController]
	public class OpenAccessController : ControllerBase
	{
		private readonly TruCastContext _dbContext;
		private IWebHostEnvironment _hostEnvironment;
		private readonly TokenBlacklistService _tokenBlacklistService;
		private readonly IConfiguration _configuration;
		private readonly EmailService _emailService;
		private readonly ErrorResponseService _errorResponseService;
		private readonly HttpClient _httpClient;
		private readonly GeneralService _generalService;
		private readonly FirebaseMessagingService _firebaseMessagingService;
		//private static readonly ConcurrentDictionary<string, bool> _errorCache = new ConcurrentDictionary<string, bool>();
		private const string LogoImage = "https://yourdomain.com/default-logo.jpg";
		public OpenAccessController(TruCastContext dbContext, IWebHostEnvironment hostEnvironment, TokenBlacklistService tokenBlacklistService, IConfiguration configuration, EmailService emailService, ErrorResponseService errorResponseService, HttpClient httpClient, GeneralService generalService, FirebaseMessagingService firebaseMessagingService)
		{
			_dbContext = dbContext;
			_hostEnvironment = hostEnvironment;
			_tokenBlacklistService = tokenBlacklistService;
			_configuration = configuration;
			_emailService = emailService;
			_errorResponseService = errorResponseService;
			_httpClient = httpClient;
			_generalService = generalService;
			_firebaseMessagingService = firebaseMessagingService;
		}
		[AllowAnonymous]
		[HttpPost("GetChannelDetailsWeb")]
		public async Task<ActionResult> GetChannelDetailsWeb([FromQuery] string? channelType = null,
    [FromQuery] bool? IsExternalUser = false,
    [FromQuery] List<int>? channelIds = null)
		{
			try
			{

                // Fetch active channel details with optional filtering
                //LogToFile($"Hello from GetChannelDetails");
                //LogToFile($"\nReceived API request - GetChannelDetails. ChannelName: {channelName}");
                var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);
				//LogToFile($"\nFirst call");
				if (!string.IsNullOrEmpty(channelType))
				{
					//channelQuery = channelQuery.Where(c => c.ChannelName.Contains(channelName));
					if (channelType.ToLower() == "mobile")
						channelQuery = channelQuery.Where(c => c.IsStream == false);
					else if (channelType.ToLower() == "stream")
						channelQuery = channelQuery.Where(c => c.IsStream == true);

				}
                if (IsExternalUser == true && channelIds != null && channelIds.Count > 0)
                {
                    // channelIds actually contains stationIds
                    channelQuery = channelQuery.Where(c => channelIds.Contains(c.ID));
                }

                var channelList = await channelQuery.ToListAsync();
//LogToFile($"\nSecond call");

                if (channelList == null || channelList.Count == 0)
				{
					var errorResponse = new
					{
						StatusCode = 201,
						Message = "No Channel Found",
						Entity = "channelList"
					};
					return Ok(errorResponse);
				}

				// Create the response with proper image URLs for Logo and Banner
				var response = channelList.Select(channel => new
				{
					ID = channel.ID,
					ChannelName = channel.ChannelName,
					Description = !string.IsNullOrEmpty(channel.Description) ? channel.Description : "",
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
					CreatedAt = channel.CreatedAt,
					ExternalGroup = channel.ExternalGroup,
					MountPoint = channel.MountPoint,
					ZipCode = !string.IsNullOrEmpty(channel.ZipCode) ? channel.ZipCode : ""
				});
				ResponseData data = new();
				data.StatusCode = 200;
				data.Details = response;
				data.Message = "Channel List fetched successfully";
				var successResponse = new
				{
					StatusCode = 200,
					Message = "Channel List fetched successfully",
					Entity = response
				};
				//LogToFile($"\nAfter Success");
				//LogToFile($"\nBefore returning OK. Response: {JsonConvert.SerializeObject(successResponse)}");
				return StatusCode(successResponse.StatusCode, successResponse);
			}
			catch (Exception ex)
			{
				//LogToFile($"Error in GetChannelDetails: {ex.Message}\nStackTrace: {ex.StackTrace}");
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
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
		[HttpGet]
		[Route("GetAllUsersWeb")]
		public async Task<IActionResult> GetAllUsersWeb()
		{
			try
			{
				// Fetch all users
				var users = await _dbContext.UserDetails
	.Where(u => (u.UserRole == 2 || u.UserRole == 3) && u.IsActive)
	.ToListAsync(); // Fetch data first

				var userList = users.Select(u => new
				{
					u.Id,
					u.UserId,
					u.FirstName,
					u.UserEmail,
					u.PhoneNumber,
					Address = string.IsNullOrEmpty(u.Address) ? "" : u.Address,
					u.UserRole,
					u.CreatedOn,
					ProfilePic = GetImageUrlImage(u.ProfilePic), // Now it runs in memory
				}).ToList();

				if (!userList.Any())
				{
					var errorResponse = new
					{
						StatusCode = 201,
						Message = "No User Found",
						Entity = ""
					};
					return Ok(errorResponse);
				}

				// success response
				var successResponse = new
				{
					StatusCode = 200,
					Message = "Users fetched successfully",
					Entity = userList
				};

				return Ok(successResponse);
			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpGet]
		[Route("GetChannelAssigned")]
		public async Task<IActionResult> GetChannelAssigned([FromQuery] int UserId)
		{
			try
			{
				if (UserId <= 0)
				{
					return BadRequest("Invalid UserId");
				}

				// Fetch all channels
				var channels = await _dbContext.ChannelDetails.Where(x => x.IsActive).ToListAsync();

				// Get ChannelIDs assigned to the user
				var assignedChannelIds = await _dbContext.UserChannelMapping
											.Where(ucm => ucm.UserID == UserId && ucm.IsActive)
											.Select(ucm => ucm.ChannelID)
											.ToListAsync();

				// Prepare response with IsAssigned flag
				var response = channels.Select(channel => new
				{
					channel.ID,
					channel.ChannelName,
					IsAssigned = assignedChannelIds.Contains(channel.ID) // Flag to check assignment
				}).ToList();
				var successResponse = new
				{
					StatusCode = 200,
					Message = "Users fetched successfully",
					Entity = response
				};
				return Ok(successResponse);
			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpGet]
		[Route("GetChannelAssignedExternal")]
		public async Task<IActionResult> GetChannelAssignedExternal([FromQuery] string UserId)
		{
			try
			{
				if (string.IsNullOrEmpty(UserId))
				{
					return BadRequest("Invalid UserId");
				}

				// Fetch all channels
				var channels = await _dbContext.ChannelDetails.Where(x => x.IsActive).ToListAsync();

				// Get ChannelIDs assigned to the user
				var assignedChannelIds = await _dbContext.UserChannelMapping
											.Where(ucm => ucm.ExternalUserId == UserId && ucm.IsActive)
											.Select(ucm => ucm.ChannelID)
											.ToListAsync();

				// Prepare response with IsAssigned flag
				var response = channels.Select(channel => new
				{
					channel.ID,
					channel.ChannelName,
					IsAssigned = assignedChannelIds.Contains(channel.ID) // Flag to check assignment
				}).ToList();
				var successResponse = new
				{
					StatusCode = 200,
					Message = "Users fetched successfully",
					Entity = response
				};
				return Ok(successResponse);
			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpPost]
		[Route("MapChannelToUser")]
		public async Task<IActionResult> MapChannelToUser([FromForm] MapChannelRequest model)
		{
			try
			{
				if (model == null || model.UserId <= 0 || model.ChannelId <= 0)
				{
					return BadRequest("Invalid request parameters");
				}
				UserChannelMapping userChannelMapping = new();


				userChannelMapping = await _dbContext.UserChannelMapping.FirstOrDefaultAsync(x => x.ChannelID == model.ChannelId && x.UserID == model.UserId);
				if (userChannelMapping != null)
				{
					userChannelMapping.IsActive = true;
					_dbContext.UserChannelMapping.Update(userChannelMapping);
					await _dbContext.SaveChangesAsync();
				}
				else
				{
					userChannelMapping = new();
					userChannelMapping.UserID = model.UserId;
					userChannelMapping.ChannelID = model.ChannelId;
					userChannelMapping.IsExternalUser = false;
					userChannelMapping.IsActive = true;
					await _dbContext.UserChannelMapping.AddAsync(userChannelMapping);
					await _dbContext.SaveChangesAsync();
				}

				var successResponse = new
				{
					StatusCode = 200,
					Message = "Channel mapped successfully",
				};

				return Ok(successResponse);

			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		[HttpPost]
		[Route("RemoveChannelFromUser")]
		public async Task<IActionResult> RemoveChannelFromUser([FromForm] MapChannelRequest model)
		{
			try
			{
				if (model == null || model.UserId <= 0 || model.ChannelId <= 0)
				{
					return BadRequest("Invalid request parameters");
				}


				UserChannelMapping userChannelMapping = await _dbContext.UserChannelMapping.FirstOrDefaultAsync(x => x.ChannelID == model.ChannelId && x.UserID == model.UserId);
				if (userChannelMapping != null)
				{
					userChannelMapping.IsActive = false;
					_dbContext.UserChannelMapping.Update(userChannelMapping);
					await _dbContext.SaveChangesAsync();
				}


				var successResponse = new
				{
					StatusCode = 200,
					Message = "Channel removed successfully",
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
		[Route("GetUserChannels")]
		public async Task<IActionResult> GetUserChannels([FromQuery] int UserId)
		{
			try
			{
				if (UserId <= 0)
				{
					return BadRequest("Invalid request parameters");
				}


				List<UserChannelMapping> userChannelMapping = await _dbContext.UserChannelMapping.Where(x => x.UserID == UserId && x.IsActive).ToListAsync();

				if (userChannelMapping == null || userChannelMapping.Count <= 0)
				{
					var errorResponse = new
					{
						StatusCode = 201,
						Message = "No Channel Found",
						Entity = "channelList"
					};
					return Ok(errorResponse);
				}
				List<int> channelIds = userChannelMapping.Select(x => x.ChannelID).ToList();
				var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive && channelIds.Contains(c.ID));

				var channelList = await channelQuery.ToListAsync();
				foreach (var item in channelList)
				{
					item.Logo = GetImageUrl(item.Logo);
				}
				var successResponse = new
				{
					StatusCode = 200,
					Message = "Channel Found successfully",
					Entity = channelList
				};

				return Ok(successResponse);

			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpPost("GetChannelDetailByIdWeb")]
		public async Task<IActionResult> GetChannelDetailByIdWeb(ChannelDetailRequestViewModel request)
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
				var randomData = _dbContext.RequestSong
	.OrderBy(x => Guid.NewGuid())
	.Take(10).Select(x => x.SongName)
	.ToList();
				// Prepare the response with proper image URLs for Logo and Banner
				var response = new
				{
					ID = channel.ID,
					ChannelName = channel.ChannelName,
					Description = channel.Description,
					Link = channel.Link,
					StreamUrl = channel.StreamUrl,
					LogoUrl = GetImageUrl(channel.Logo),  // Convert image filename to URL
					BannerUrl = GetImageUrl(channel.Banner), // Convert image filename to URL
					PlayerLogoUrl = GetImageUrl(channel.PlayerLogo),
					AdBannerLeftUrl = string.IsNullOrEmpty(channel.AdBannerLeft) ? "" : GetImageUrl(channel.AdBannerLeft),
					AdBannerRightUrl = string.IsNullOrEmpty(channel.AdBannerRight) ? "" : GetImageUrl(channel.AdBannerRight),
					YoutubeLink = channel.YoutubeLink,
					InstagramLink = channel.InstagramLink,
					FacebookLink = channel.FacebookLink,
					SnapchatLink = channel.SnapchatLink,
					TwitterLink = channel.TwitterLink,
					ArtistName = channel.ArtistName,
					TitleName = channel.TitleName,
					IsActive = channel.IsActive,
					CreatedAt = channel.CreatedAt,
					SongList = randomData,
					StreamId = channel.StreamId,
					AdLink = channel.AdLink,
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
					ExternalGroup = channel.ExternalGroup,
					RssFeedLink = channel.RssFeedLink,
					PingId = channel.PingId,
					IsStream = channel.IsStream,
					Stream = string.IsNullOrEmpty(channel.Stream) ? "" : channel.Stream,
					MountPoint = string.IsNullOrEmpty(channel.MountPoint) ? "" : channel.MountPoint,
					Port = channel.Port,
					Password = string.IsNullOrEmpty(channel.Password) ? "" : channel.Password,
					Cid = channel.Cid,
					SSLPort = channel.SSL_Port,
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
		[AllowAnonymous]
		[HttpPost("GetChannelDetailByIdPlayer")]
		public async Task<IActionResult> GetChannelDetailByIdPlayer(ChannelDetailRequestViewModel request)
		{
			if (request == null || request.ID <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}

			try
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
				// Fetch the channel details from the database by ID
				var channel = await _dbContext.ChannelDetails
									.Where(c => c.ID == request.ID && c.IsActive) // Ensure IsActive is true
									.FirstOrDefaultAsync();

				if (channel == null)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
					return NotFound(errorResponse);
				}
				var randomData = _dbContext.RequestSong
	.OrderBy(x => Guid.NewGuid())
	.Take(10).Select(x => x.SongName)
	.ToList();
				List<string> vUrls = new();
				if (!string.IsNullOrEmpty(channel.MountPoint))
				{
					var vUrl = await _generalService.GetVideoUrls(streamApi, channel.MountPoint, channel.ID);
					if (vUrl != null && vUrl.Count > 0)
					{
						vUrls = vUrl;
					}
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
					AdBannerLeftUrl = string.IsNullOrEmpty(channel.AdBannerLeft) ? "" : GetImageUrl(channel.AdBannerLeft),
					AdBannerRightUrl = string.IsNullOrEmpty(channel.AdBannerRight) ? "" : GetImageUrl(channel.AdBannerRight),
					YoutubeLink = channel.YoutubeLink,
					InstagramLink = channel.InstagramLink,
					FacebookLink = channel.FacebookLink,
					SnapchatLink = channel.SnapchatLink,
					TwitterLink = channel.TwitterLink,
					ArtistName = channel.ArtistName,
					TitleName = channel.TitleName,
					IsActive = channel.IsActive,
					CreatedAt = channel.CreatedAt,
					SongList = randomData,
					StreamId = channel.StreamId,
					AdLink = channel.AdLink,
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
					VideoUrls = vUrls,
					StreamUrl = channel.StreamUrl,
					MountPoint = !string.IsNullOrEmpty(channel.MountPoint) ? channel.MountPoint : "",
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
		[AllowAnonymous]
		[HttpPost("CheckLiveStreamMetaData")]
		public async Task<IActionResult> CheckLiveStreamMetaData([FromForm] int ChannelId, CancellationToken cancellationToken)
		{
			ChannelDetails channelDetails = await _dbContext.ChannelDetails.FirstOrDefaultAsync(c => c.ID == ChannelId);
			if (channelDetails == null)
			{
				return BadRequest(new { Message = "Channel not found." });
			}
			string streamUrl = channelDetails.Link;
			try
			{

				if (!string.IsNullOrEmpty(streamUrl))
				{
					if (!Uri.TryCreate(streamUrl, UriKind.Absolute, out var uri) ||
					(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
					{
						return BadRequest(new { Message = "Invalid stream URL format." });
					}
				}
				else
				{
					return BadRequest(new { Message = "Stream URL not provided or invalid format." });
				}
				using (HttpClient client = new HttpClient())
				{
					client.DefaultRequestHeaders.Add("Icy-MetaData", "1"); // Request ICY metadata

					using (var response = await client.GetAsync(streamUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
					{
						if (!response.IsSuccessStatusCode)
						{
							//stream url logic
							if (!string.IsNullOrEmpty(channelDetails.StreamUrl))
							{
								string meta = await _generalService.GetStreamTitleAsync(channelDetails.StreamUrl);
								if (!string.IsNullOrEmpty(meta))
								{
									var parts = meta.Split('-', StringSplitOptions.RemoveEmptyEntries)
					.Select(p => p.Trim())
					.ToArray();

									string artist = parts.Length > 0 ? parts[0] : string.Empty;
									string title = parts.Length > 1 ? parts[1] : string.Empty;
									string album = parts.Length > 2 ? parts[2] : string.Empty;

									return Ok(new
									{
										StreamTitle = meta,
										StreamUrl = streamUrl,
										Artist = artist,
										Title = title,
										Album = album
									});
								}
								else
								{
									return Ok(new
									{
										StreamTitle = string.Empty,
										StreamUrl = streamUrl,
										Artist = string.Empty,
										Title = string.Empty,
										Album = string.Empty
									});
								}
							}
							else
								return StatusCode((int)response.StatusCode, new { Message = "Failed to connect to the stream." });
						}

						// Check if the server supports ICY metadata
						if (response.Headers.Contains("icy-metaint"))
						{
							int metaInt = int.Parse(response.Headers.GetValues("icy-metaint").First());
							var metadata = await ReadStreamMetadataAsync(client, streamUrl, metaInt, cancellationToken);
							if (metadata.TryGetValue("Message", out string msg) && msg != "No metadata available in stream.")
							{
								if (!string.IsNullOrEmpty(channelDetails.StreamUrl))
								{
									string meta = await _generalService.GetStreamTitleAsync(channelDetails.StreamUrl);
									if (!string.IsNullOrEmpty(meta))
									{
										var parts = meta.Split('-', StringSplitOptions.RemoveEmptyEntries)
						.Select(p => p.Trim())
						.ToArray();

										string artist = parts.Length > 0 ? parts[0] : string.Empty;
										string title = parts.Length > 1 ? parts[1] : string.Empty;
										string album = parts.Length > 2 ? parts[2] : string.Empty;

										return Ok(new
										{
											StreamTitle = meta,
											StreamUrl = streamUrl,
											Artist = artist,
											Title = title,
											Album = album
										});
									}
									else
									{
										return Ok(new
										{
											StreamTitle = string.Empty,
											StreamUrl = streamUrl,
											Artist = string.Empty,
											Title = string.Empty,
											Album = string.Empty
										});
									}
								}
							}
							return Ok(metadata);
						}
						else
						{
							if (!string.IsNullOrEmpty(channelDetails.StreamUrl))
							{
								string meta = await _generalService.GetStreamTitleAsync(channelDetails.StreamUrl);
								if (!string.IsNullOrEmpty(meta))
								{
									var parts = meta.Split('-', StringSplitOptions.RemoveEmptyEntries)
					.Select(p => p.Trim())
					.ToArray();

									string artist = parts.Length > 0 ? parts[0] : string.Empty;
									string title = parts.Length > 1 ? parts[1] : string.Empty;
									string album = parts.Length > 2 ? parts[2] : string.Empty;

									return Ok(new
									{
										StreamTitle = meta,
										StreamUrl = streamUrl,
										Artist = artist,
										Title = title,
										Album = album
									});
								}
								else
								{
									return Ok(new
									{
										StreamTitle = string.Empty,
										StreamUrl = streamUrl,
										Artist = string.Empty,
										Title = string.Empty,
										Album = string.Empty
									});
								}
							}
							//
							return Ok(new { Message = "Stream does not provide ICY metadata." });
						}
					}
				}
			}
			catch (Exception ex)
			{
				if (!string.IsNullOrEmpty(channelDetails.StreamUrl))
				{
					string meta = await _generalService.GetStreamTitleAsync(channelDetails.StreamUrl);
					if (!string.IsNullOrEmpty(meta))
					{
						var parts = meta.Split('-', StringSplitOptions.RemoveEmptyEntries)
		.Select(p => p.Trim())
		.ToArray();

						string artist = parts.Length > 0 ? parts[0] : string.Empty;
						string title = parts.Length > 1 ? parts[1] : string.Empty;
						string album = parts.Length > 2 ? parts[2] : string.Empty;

						return Ok(new
						{
							StreamTitle = meta,
							StreamUrl = streamUrl,
							Artist = artist,
							Title = title,
							Album = album
						});
					}
					else
					{
						return Ok(new
						{
							StreamTitle = string.Empty,
							StreamUrl = streamUrl,
							Artist = string.Empty,
							Title = string.Empty,
							Album = string.Empty
						});
					}
				}
				return StatusCode(500, new { Message = ex.Message });
			}
		}
		[AllowAnonymous]
		[HttpPost("CheckLiveStreamMetaData1")]
		public async Task<IActionResult> CheckLiveStreamMetaData1([FromForm] string streamUrl, CancellationToken cancellationToken)
		{
			try
			{
				if (!Uri.TryCreate(streamUrl, UriKind.Absolute, out var uri) ||
					(uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
				{
					return BadRequest(new { Message = "Invalid stream URL format." });
				}

				using (HttpClient client = new HttpClient())
				{
					client.DefaultRequestHeaders.Add("Icy-MetaData", "1"); // Request ICY metadata

					using (var response = await client.GetAsync(streamUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken))
					{
						if (!response.IsSuccessStatusCode)
						{
							return StatusCode((int)response.StatusCode, new { Message = "Failed to connect to the stream." });
						}

						// Check if the server supports ICY metadata
						if (response.Headers.Contains("icy-metaint"))
						{
							int metaInt = int.Parse(response.Headers.GetValues("icy-metaint").First());
							var metadata = await ReadStreamMetadataAsync(client, streamUrl, metaInt, cancellationToken);

							return Ok(metadata);
						}
						else
						{
							return Ok(new { Message = "Stream does not provide ICY metadata." });
						}
					}
				}
			}
			catch (Exception ex)
			{
				return StatusCode(500, new { Message = ex.Message });
			}
		}

		private async Task<Dictionary<string, string>> ReadStreamMetadataAsync(HttpClient client, string url, int metaInt, CancellationToken cancellationToken)
		{
			using (var stream = await client.GetStreamAsync(url, cancellationToken))
			{
				byte[] buffer = new byte[metaInt + 512];
				int bytesRead = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken);

				if (bytesRead > metaInt)
				{
					int metadataLength = buffer[metaInt] * 16;
					if (metadataLength > 0)
					{
						string metadata = Encoding.UTF8.GetString(buffer, metaInt + 1, metadataLength);
						return ParseStreamMetadata(metadata);
					}
				}
			}

			return new Dictionary<string, string> { { "Message", "No metadata available in stream." } };
		}

		private Dictionary<string, string> ParseStreamMetadata(string metadata)
		{
			var metadataDict = new Dictionary<string, string>();

			var matches = Regex.Matches(metadata, "(\\w+)='(.*?)';");
			foreach (Match match in matches)
			{
				if (match.Groups.Count == 3)
				{
					metadataDict[match.Groups[1].Value] = match.Groups[2].Value;
				}
			}

			// Extract Artist & Title if available
			if (metadataDict.TryGetValue("StreamTitle", out string streamTitle))
			{
				var (artist, title, album) = ExtractArtistAndTitle(streamTitle);
				metadataDict["Artist"] = artist;
				metadataDict["Title"] = title;
				metadataDict["Album"] = album;
			}

			return metadataDict;
		}

		private (string artist, string title, string album) ExtractArtistAndTitle(string streamTitle)
		{
			if (string.IsNullOrWhiteSpace(streamTitle))
				return ("Unknown Artist", "Unknown Title", "Unknown Album");

			// Normalize separators (convert ~ to -)
			string cleanedTitle = streamTitle.Replace("~", "-").Trim();

			// Remove trailing "-" if present
			cleanedTitle = Regex.Replace(cleanedTitle, @"[-\s]+$", "").Trim();

			// Split based on "-" or "~"
			var parts = cleanedTitle.Split(new[] { "-", "~" }, StringSplitOptions.RemoveEmptyEntries)
									.Select(p => p.Trim())
									.ToArray();

			// Extract artist, title, and album based on the number of parts
			string artist = parts.Length > 0 ? parts[0] : "Unknown Artist";
			string title = parts.Length > 1 ? parts[1] : "Unknown Title";
			string album = parts.Length > 2 ? parts[2] : "Unknown Album";

			return (artist, title, album);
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
		private string GetImageUrlImage(string fileName)
		{
			if (string.IsNullOrEmpty(fileName))
			{
				// Return placeholder image URL if Logo or Banner is missing
				var placeholderUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Documents/Users/Images/avatar-default.jpg";
				return placeholderUrl;
			}

			var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Documents/Users/Images";
			return $"{baseUrl}/{fileName}";
		}
		[AllowAnonymous]
		[HttpGet("fetch")]
		public async Task<IActionResult> GetTracks([FromQuery] int StreamId)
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
			ChannelDetails details = await _dbContext.ChannelDetails.FirstOrDefaultAsync(x => x.ID == StreamId);
			if (details != null && !string.IsNullOrEmpty(details?.MountPoint))
			{
				string externalApiUrl = streamApi + "api/OpenAccess/GetRecentlyPlayed?MountPoint=" + details.MountPoint;

				try
				{
					var response = await _httpClient.GetAsync(externalApiUrl);
					response.EnsureSuccessStatusCode();

					var data = await response.Content.ReadAsStringAsync();
					return Content(data, "application/json");
				}
				catch (HttpRequestException ex)
				{
					return StatusCode(500, $"Error fetching data: {ex.Message}");
				}
			}
			else
			{
				return StatusCode(404, $"Mount not found");
			}
		}
		[AllowAnonymous]
		[HttpGet("fetch1")]
		public async Task<IActionResult> GetTracks1([FromQuery] int StreamId)
		{
			string externalApiUrl = "https://ads.streamkast.co/api/played/" + StreamId;

			try
			{
				var response = await _httpClient.GetAsync(externalApiUrl);
				response.EnsureSuccessStatusCode();

				var data = await response.Content.ReadAsStringAsync();
				return Content(data, "application/json");
			}
			catch (HttpRequestException ex)
			{
				return StatusCode(500, $"Error fetching data: {ex.Message}");
			}
		}
		[AllowAnonymous]
		[HttpPost("GetChannelPlayerSettings")]
		public async Task<ActionResult> GetChannelPlayerSettings([FromQuery] int ChannelId)
		{
			try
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
				// Fetch the channel details from the database by ID
				var channel1 = await _dbContext.ChannelDetails
				.Where(c => c.ID == ChannelId && c.IsActive) // Ensure IsActive is true
									.FirstOrDefaultAsync();

				if (channel1 == null)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
					return NotFound(errorResponse);
				}
				var randomData = _dbContext.RequestSong
	.OrderBy(x => Guid.NewGuid())
	.Take(10).Select(x => x.SongName)
	.ToList();
				List<string> vUrls = new();
				if (!string.IsNullOrEmpty(channel1.MountPoint))
				{
					var vUrl = await _generalService.GetVideoUrls(streamApi, channel1.MountPoint, channel1.ID);
					if (vUrl != null && vUrl.Count > 0)
					{
						vUrls = vUrl;
					}
				}
				var result = (from channel in _dbContext.ChannelDetails
							  join settings in _dbContext.ChannelPlayerSetting
							  on channel.ID equals settings.ChannelId into channelSettings
							  from setting in channelSettings.DefaultIfEmpty() // Left join to include channels with no settings
							  where channel.IsActive && channel.ID == ChannelId
							  select new
							  {
								  ChannelId = channel.ID,
								  channel.ChannelName,
								  channel.YoutubeLink,
								  channel.InstagramLink,
								  channel.FacebookLink,
								  channel.SnapchatLink,
								  channel.TwitterLink,
								  channel.TikTokLink,
								  channel.Link,
								  Logo = channel.Logo,
								  Banner = channel.Banner,
								  PlayerLogo = channel.PlayerLogo,
								  MPlayeColor = setting != null ? setting.MPlayeColor : "#310525",
								  MAlbumColor = setting != null ? setting.MAlbumColor : "#FFFFFF",
								  MArtistColor = setting != null ? setting.MArtistColor : "#FFFFFF",
								  MVolumeColor = setting != null ? setting.MVolumeColor : "#FFFFFF",
								  MPlayButtonColor = setting != null ? setting.MPlayButtonColor : "#FFFFFF",
								  MSocialIconColor = setting != null ? setting.MSocialIconColor : "#FFFFFF",
								  MArtistFont = setting != null ? setting.MArtistFont : null,
								  MAlbumFont = setting != null ? setting.MAlbumFont : null,
								  VideoUrls = vUrls

							  })
				  .AsEnumerable() // Ensure GetImageUrl runs in memory
				  .Select(c => new
				  {
					  c.ChannelId,
					  c.ChannelName,
					  c.YoutubeLink,
					  c.InstagramLink,
					  c.FacebookLink,
					  c.SnapchatLink,
					  c.TwitterLink,
					  c.TikTokLink,
					  c.Link,
					  LogoUrl = GetImageUrl(c.Logo),
					  BannerUrl = GetImageUrl(c.Banner),
					  PlayerLogoUrl = GetImageUrl(c.PlayerLogo),
					  c.MPlayeColor,
					  c.MAlbumColor,
					  c.MArtistColor,
					  c.MVolumeColor,
					  c.MPlayButtonColor,
					  c.MSocialIconColor,
					  c.MArtistFont,
					  c.MAlbumFont,
					  c.VideoUrls
				  })
				  .FirstOrDefault();
				if (result == null)
				{
					var errorResponse = new
					{
						StatusCode = 201,
						Message = "No Setting Found",
						Entity = "channelList"
					};
					return Ok(errorResponse);
				}
				ResponseData data = new();
				data.StatusCode = 200;
				data.Details = result;
				data.Message = "Channel Settings fetched successfully";
				return StatusCode(data.StatusCode, data);
			}
			catch (Exception ex)
			{
				LogToFile($"Error in GetChannelDetails: {ex.Message}\nStackTrace: {ex.StackTrace}");
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[AllowAnonymous]
		[HttpPost("AddUpdateChannelSetting")]
		public async Task<IActionResult> UpdateChannelDetailsById([FromForm] ChannelPlayerSettingRequest model)
		{
			if (model == null || model.ChannelId <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the existing channel by ID
				var existingChannel = await _dbContext.ChannelPlayerSetting.FirstOrDefaultAsync(x => x.ChannelId == model.ChannelId);
				if (existingChannel == null)

				{
					existingChannel = new();
					existingChannel.ChannelId = model.ChannelId;
					existingChannel.MPlayeColor = model.MPlayeColor;
					existingChannel.MAlbumColor = model.MAlbumColor;
					existingChannel.MArtistColor = model.MArtistColor;
					existingChannel.MVolumeColor = model.MVolumeColor;
					existingChannel.MPlayButtonColor = model.MPlayButtonColor;
					existingChannel.MSocialIconColor = model.MSocialIconColor;
					existingChannel.MArtistFont = model.MArtistFont;
					existingChannel.MAlbumFont = model.MAlbumFont;

					_dbContext.ChannelPlayerSetting.Add(existingChannel);
					await _dbContext.SaveChangesAsync();
					var response = new
					{
						Status = 200,
						Message = "Channel setting created successfully",
						Details = existingChannel
					};

					return Ok(response);
				}

				else
				{
					// Update existing channel setting
					existingChannel.MPlayeColor = model.MPlayeColor;
					existingChannel.MAlbumColor = model.MAlbumColor;
					existingChannel.MArtistColor = model.MArtistColor;
					existingChannel.MVolumeColor = model.MVolumeColor;
					existingChannel.MPlayButtonColor = model.MPlayButtonColor;
					existingChannel.MSocialIconColor = model.MSocialIconColor;
					existingChannel.MArtistFont = model.MArtistFont;
					existingChannel.MAlbumFont = model.MAlbumFont;

					_dbContext.ChannelPlayerSetting.Update(existingChannel);
					await _dbContext.SaveChangesAsync();
					var response = new
					{
						Status = 200,
						Message = "Channel setting updated successfully",
						Details = existingChannel
					};

					return Ok(response);
				}






			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[AllowAnonymous]
		[HttpPost("CreateSchedule")]
		public async Task<IActionResult> CreateSchedule([FromForm] ChannelSchedulerAddRequest model)
		{
			if (model == null || model.ChannelId <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the existing channel by ID
				bool isOverlapping = await _dbContext.ChannelScheduler.AnyAsync(s =>
		  s.UserId == model.UserId &&
		  s.ScheduleDay == model.ScheduleDay &&
		  ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
		   (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
		   (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

				if (isOverlapping)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(409, "Schedule conflicts with an existing entry.");
					return Conflict(errorResponse);
				}

				// Create new schedule
				ChannelScheduler scheduler = new()
				{
					ChannelId = model.ChannelId,
					StartTime = model.StartTime,
					EndTime = model.EndTime,
					ScheduleDay = model.ScheduleDay,
					IpAddress = model.IpAddress,
					UserId = model.UserId,
					ScheduleDayName = model.ScheduleDayName
				};

				_dbContext.ChannelScheduler.Add(scheduler);
				await _dbContext.SaveChangesAsync();

				var response = new
				{
					Status = 200,
					Message = "Channel schedule created successfully",
					Details = scheduler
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
		[HttpPost("UpdateSchedule")]
		public async Task<IActionResult> UpdateSchedule([FromForm] ChannelScheduler model)
		{
			if (model == null || model.Id <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the existing channel by ID
				ChannelScheduler channelScheduler = await _dbContext.ChannelScheduler.FirstOrDefaultAsync(x => x.Id == model.Id);
				if (channelScheduler != null)
				{
					bool isOverlapping = await _dbContext.ChannelScheduler.AnyAsync(s =>
					s.Id != model.Id &&
					s.UserId == model.UserId &&
	  s.ScheduleDay == model.ScheduleDay &&
	  ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
	   (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
	   (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

					if (isOverlapping)
					{
						var errorResponse = _errorResponseService.CreateErrorResponse(409, "Schedule conflicts with an existing entry.");
						return Conflict(errorResponse);
					}

					// Create new schedule
					channelScheduler.ChannelId = model.ChannelId;
					channelScheduler.StartTime = model.StartTime;
					channelScheduler.EndTime = model.EndTime;
					channelScheduler.ScheduleDay = model.ScheduleDay;
					channelScheduler.IpAddress = model.IpAddress;
					channelScheduler.UserId = model.UserId;
					channelScheduler.ScheduleDayName = model.ScheduleDayName;
					_dbContext.Entry(channelScheduler).State = EntityState.Modified;
					await _dbContext.SaveChangesAsync();

					var response = new
					{
						Status = 200,
						Message = "Channel schedule updated successfully",
						Details = channelScheduler
					};
					return Ok(response);
				}

				else
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(201, "Channel Dont Exist");
					return BadRequest(errorResponse);
				}


			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[AllowAnonymous]
		[HttpPost("DeleteSchedule")]
		public async Task<IActionResult> DeleteSchedule([FromQuery] int Id)
		{
			if (Id == null || Id <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{

				// Find the existing channel by ID
				ChannelScheduler channelScheduler = await _dbContext.ChannelScheduler.FirstOrDefaultAsync(x => x.Id == Id);
				if (channelScheduler != null)
				{

					_dbContext.Entry(channelScheduler).State = EntityState.Deleted;
					await _dbContext.SaveChangesAsync();

					var response = new
					{
						Status = 200,
						Message = "Channel schedule deleted successfully",
						Details = channelScheduler
					};
					return Ok(response);
				}

				else
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(201, "Channel Dont Exist");
					return BadRequest(errorResponse);
				}


			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		[AllowAnonymous]
		[HttpGet("GetSchedule")]
		public async Task<IActionResult> GetSchedule([FromQuery] int Id = 0)
		{
			try
			{

				if (Id == 0)
				{
					var schedules = await _dbContext.ChannelScheduler.ToListAsync();

					var formattedSchedules = schedules.Select(s => new
					{
						s.Id,
						s.ChannelId,
						s.UserId,
						UserName = _dbContext.UserDetails.FirstOrDefault(u => u.Id == s.UserId)?.FirstName,
						ChannelName = _dbContext.ChannelDetails.FirstOrDefault(c => c.ID == s.ChannelId)?.ChannelName,
						s.IpAddress,
						s.StartTime,
						s.EndTime,
						StartTimeStr = DateTime.Today.Add(s.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
						EndTimeStr = DateTime.Today.Add(s.EndTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
						s.ScheduleDay,
						s.ScheduleDayName
					}).ToList();

					return Ok(formattedSchedules);
				}
				else
				{
					var schedules = await _dbContext.ChannelScheduler.Where(x => x.UserId == Id).ToListAsync();

					var formattedSchedules = schedules.Select(s => new
					{
						s.Id,
						s.ChannelId,
						s.UserId,
						ChannelName = _dbContext.ChannelDetails.FirstOrDefault(c => c.ID == s.ChannelId)?.ChannelName,
						s.StartTime,
						s.EndTime,
						StartTimeStr = DateTime.Today.Add(s.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
						EndTimeStr = DateTime.Today.Add(s.EndTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
						s.ScheduleDay,
						s.ScheduleDayName
					}).ToList();

					return Ok(formattedSchedules);
				}
			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		[AllowAnonymous]
		[HttpPost("CreateShowSchedule")]
		public async Task<IActionResult> CreateShowSchedule([FromForm] ChannelShowSchedulerAddRequest model)
		{
			if (model == null || model.ChannelId <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the existing channel by ID
				bool isOverlapping = await _dbContext.ChannelShowScheduler.AnyAsync(s =>
		  s.ChannelId == model.ChannelId &&
		  s.ScheduleDay == model.ScheduleDay &&
		  ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
		   (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
		   (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

				if (isOverlapping)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(409, "Show Schedule conflicts with an existing entry.");
					return Conflict(errorResponse);
				}

				// Create new ShowSchedule
				ChannelShowScheduler ShowScheduler = new()
				{
					ChannelId = model.ChannelId,
					StartTime = model.StartTime,
					EndTime = model.EndTime,
					ScheduleDay = model.ScheduleDay,
					ShowName = model.ShowName,
					ScheduleDayName = model.ScheduleDayName
				};

				_dbContext.ChannelShowScheduler.Add(ShowScheduler);
				await _dbContext.SaveChangesAsync();

				var response = new
				{
					Status = 200,
					Message = "Channel ShowSchedule created successfully",
					Details = ShowScheduler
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
		[HttpPost("UpdateShowSchedule")]
		public async Task<IActionResult> UpdateShowSchedule([FromForm] ChannelShowScheduler model)
		{
			if (model == null || model.Id <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the existing channel by ID
				ChannelShowScheduler channelShowScheduler = await _dbContext.ChannelShowScheduler.FirstOrDefaultAsync(x => x.Id == model.Id);
				if (channelShowScheduler != null)
				{
					bool isOverlapping = await _dbContext.ChannelShowScheduler.AnyAsync(s =>
					s.Id != model.Id &&
					s.ChannelId == model.ChannelId &&
	  s.ScheduleDay == model.ScheduleDay &&
	  ((model.StartTime >= s.StartTime && model.StartTime < s.EndTime) ||
	   (model.EndTime > s.StartTime && model.EndTime <= s.EndTime) ||
	   (model.StartTime <= s.StartTime && model.EndTime >= s.EndTime)));

					if (isOverlapping)
					{
						var errorResponse = _errorResponseService.CreateErrorResponse(409, "Show Schedule conflicts with an existing entry.");
						return Conflict(errorResponse);
					}

					// Create new ShowSchedule
					channelShowScheduler.ChannelId = model.ChannelId;
					channelShowScheduler.StartTime = model.StartTime;
					channelShowScheduler.EndTime = model.EndTime;
					channelShowScheduler.ScheduleDay = model.ScheduleDay;
					channelShowScheduler.ShowName = model.ShowName;
					channelShowScheduler.ScheduleDayName = model.ScheduleDayName;
					_dbContext.Entry(channelShowScheduler).State = EntityState.Modified;
					await _dbContext.SaveChangesAsync();

					var response = new
					{
						Status = 200,
						Message = "Channel Show Schedule updated successfully",
						Details = channelShowScheduler
					};
					return Ok(response);
				}

				else
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(201, "Channel Dont Exist");
					return BadRequest(errorResponse);
				}


			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[AllowAnonymous]
		[HttpPost("DeleteShowSchedule")]
		public async Task<IActionResult> DeleteShowSchedule([FromQuery] int Id)
		{
			if (Id == null || Id <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{

				// Find the existing channel by ID
				ChannelShowScheduler channelShowScheduler = await _dbContext.ChannelShowScheduler.FirstOrDefaultAsync(x => x.Id == Id);
				if (channelShowScheduler != null)
				{

					_dbContext.Entry(channelShowScheduler).State = EntityState.Deleted;
					await _dbContext.SaveChangesAsync();

					var response = new
					{
						Status = 200,
						Message = "Channel Show Schedule deleted successfully",
						Details = channelShowScheduler
					};
					return Ok(response);
				}

				else
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(201, "Channel Dont Exist");
					return BadRequest(errorResponse);
				}


			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		[AllowAnonymous]
		[HttpGet("GetShowSchedule")]
		public async Task<IActionResult> GetShowSchedule()
		{
			try
			{

				var ShowSchedules = await _dbContext.ChannelShowScheduler.ToListAsync();

				var formattedShowSchedules = ShowSchedules.Select(s => new
				{
					s.Id,
					s.ChannelId,
					ChannelName = _dbContext.ChannelDetails.FirstOrDefault(c => c.ID == s.ChannelId)?.ChannelName,
					s.ShowName,
					s.StartTime,
					s.EndTime,
					StartTimeStr = DateTime.Today.Add(s.StartTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
					EndTimeStr = DateTime.Today.Add(s.EndTime).ToString("hh:mm tt", CultureInfo.InvariantCulture),
					s.ScheduleDay,
					s.ScheduleDayName
				}).ToList();

				return Ok(formattedShowSchedules);
			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpPost]
		[Route("MapExternalUserToChannel")]
		public async Task<IActionResult> MapExternalUserToChannel([FromForm] ExternalMapChannelRequest model)
		{
			try
			{
				if (model == null || string.IsNullOrEmpty(model.ExternalUserId) || model.ChannelId == null || model.ChannelId.Count <= 0)
				{
					return BadRequest("Invalid request parameters");
				}
				List<UserChannelMapping> lstUserChannelMapping = new List<UserChannelMapping>();
				lstUserChannelMapping = await _dbContext.UserChannelMapping.Where(x => x.ExternalUserId == model.ExternalUserId).ToListAsync();
				if (lstUserChannelMapping != null && lstUserChannelMapping.Count > 0)
				{
					foreach (var item in lstUserChannelMapping)
					{
						item.IsActive = false;
						_dbContext.UserChannelMapping.Update(item);
						await _dbContext.SaveChangesAsync();
					}
				}
				foreach (var item in model.ChannelId)
				{
					UserChannelMapping userChannelMapping = new();


					userChannelMapping = await _dbContext.UserChannelMapping.FirstOrDefaultAsync(x => x.ChannelID == item && x.ExternalUserId == model.ExternalUserId);
					if (userChannelMapping != null)
					{
						userChannelMapping.IsActive = true;
						_dbContext.UserChannelMapping.Update(userChannelMapping);
						await _dbContext.SaveChangesAsync();
					}
					else
					{
						userChannelMapping = new();
						userChannelMapping.ExternalUserId = model.ExternalUserId;
						userChannelMapping.ChannelID = item;
						userChannelMapping.IsExternalUser = true;
						userChannelMapping.IsActive = true;
						await _dbContext.UserChannelMapping.AddAsync(userChannelMapping);
						await _dbContext.SaveChangesAsync();
					}

				}

				var successResponse = new
				{
					StatusCode = 200,
					Message = "Station(s) assigned successfully",
				};

				return Ok(successResponse);

			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpPost]
		[Route("MapUserToChannelMuliple")]
		public async Task<IActionResult> MapUserToChannelMuliple([FromForm] MapChannelRequestMultiple model)
		{
			try
			{
				if (model == null || model.UserId <= 0)
				{
					return BadRequest("Invalid request parameters");
				}

				List<UserChannelMapping> lstUserChannelMapping = new List<UserChannelMapping>();
				lstUserChannelMapping = await _dbContext.UserChannelMapping.Where(x => x.UserID == model.UserId).ToListAsync();
				if (lstUserChannelMapping != null && lstUserChannelMapping.Count > 0)
				{
					foreach (var item in lstUserChannelMapping)
					{
						item.IsActive = false;
						_dbContext.UserChannelMapping.Update(item);
						await _dbContext.SaveChangesAsync();
					}
				}
				foreach (var item in model.ChannelId)
				{
					UserChannelMapping userChannelMapping = new();


					userChannelMapping = await _dbContext.UserChannelMapping.FirstOrDefaultAsync(x => x.ChannelID == item && x.UserID == model.UserId);
					if (userChannelMapping != null)
					{
						userChannelMapping.IsActive = true;
						_dbContext.UserChannelMapping.Update(userChannelMapping);
						await _dbContext.SaveChangesAsync();
					}
					else
					{
						userChannelMapping = new();
						userChannelMapping.UserID = model.UserId;
						userChannelMapping.ChannelID = item;
						userChannelMapping.IsExternalUser = false;
						userChannelMapping.IsActive = true;
						await _dbContext.UserChannelMapping.AddAsync(userChannelMapping);
						await _dbContext.SaveChangesAsync();
					}

				}

				var successResponse = new
				{
					StatusCode = 200,
					Message = "Station(s) assigned successfully",
				};

				return Ok(successResponse);

			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		[HttpPost("CreateChannelDetailsWeb")]
		public async Task<IActionResult> CreateChannelDetailsWeb([FromForm] ChannelDetailsViewModelAdd model)
		{
			try
			{
				// Save Logo and Banner files

				string logoPath = await SaveImage(model.Logo);
				string bannerPath = await SaveImage(model.Banner);
				string playerLogoPath = await SaveImage(model.PlayerLogo);
				string adBannerLeftPath = model.AdBannerLeft != null ? await SaveImage(model.AdBannerLeft) : "";
				string adBannerRightPath = model.AdBannerRight != null ? await SaveImage(model.AdBannerRight) : "";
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
				// Build ListenerUrl and StreamUrl from Link + MountPoint + Port
				string listenerUrl = "";
				string streamUrl = "";

				if (!string.IsNullOrWhiteSpace(model.Link) && !string.IsNullOrWhiteSpace(model.MountPoint))
				{
					if (Uri.TryCreate(model.Link, UriKind.Absolute, out var baseUri))
					{
						listenerUrl = $"{baseUri.Scheme}://{baseUri.Host}/{model.MountPoint}";
						if (model.Port.HasValue)
						{
							streamUrl = $"{baseUri.Scheme}://{baseUri.Host}:{model.Port}/{model.MountPoint}";
						}
					}
				}
				else
				{
					listenerUrl = model.Link;
				}

				// Create the ChannelDetails object
				var newChannel = new ChannelDetails
				{
					ChannelName = model.ChannelName, //Not Null
					Description = model.Description, //Null Allowed
					Link = listenerUrl,           // listenerUrl  
					StreamUrl = streamUrl,        // listenerUrl
					Logo = logoPath,     // Store the logo file path - Not Null
					Banner = bannerPath,  // Store the banner file path - Not Null
					PlayerLogo = playerLogoPath,
					AdBannerLeft = adBannerLeftPath,
					AdBannerRight = adBannerRightPath,
					YoutubeLink = model.YoutubeLink, //Null Allowed
					InstagramLink = model.InstagramLink, //Null Allowed
					FacebookLink = model.FacebookLink, //Null Allowed
					SnapchatLink = model.SnapchatLink, //Null Allowed
					TwitterLink = model.TwitterLink, //Null Allowed
													 //ArtistName = model.ArtistName, //by default "" Not Null
													 //TitleName = model.TitleName, //by default "" Not Null
					IsActive = true, // By default to true - Not Null
					CreatedAt = DateTime.Now,
					StreamId = model.StreamId,
					AdLink = model.AdLink,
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
					ExternalGroup = model.ExternalGroup,
					PingId = model.PingId,
					RssFeedLink = model.RssFeedLink,
					IsStream = true,
					Stream = model.Stream,
					MountPoint = model.MountPoint,
					SSL_Port = model.SSLPort,
					Cid = model.Cid,
					Port = model.Port,
					Password = model.Password
				};

				// Check if Port already exists for another MountPoint
				if (model.Port != null)
				{
					var existingChannelWithPort = await _dbContext.ChannelDetails
						.FirstOrDefaultAsync(c => c.Port == model.Port);

					if (existingChannelWithPort != null)
					{
						return Ok(new
						{
							Status = 409, // Conflict
							Message = $"Port {model.Port} is already in use by mount point '{existingChannelWithPort.MountPoint}'. Please use another port."
						});
					}
				}

				// Add to database
				_dbContext.ChannelDetails.Add(newChannel);
				await _dbContext.SaveChangesAsync();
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

				if (newChannel.MountPoint != null && newChannel.Port != null && newChannel.Password != null && newChannel.Cid != null)
				{
					MountPointRequest payload = new MountPointRequest
					{
						mount = newChannel.MountPoint,
						port = (int)newChannel.Port,
						password = newChannel.Password,
						ssl_port = (int)newChannel.SSL_Port,
						cid = newChannel.Cid.ToString()
					};
					MountPointResponse channelResponse = await _generalService.CreateMountPointAsync(payload, newChannel.Stream);
					if (channelResponse != null)
					{
						if (channelResponse.status == "error")
						{
							string msg = channelResponse.message.Contains("Mountpoint already exists")
									? "Station created successfully but mount point already existed in a different station. Please try with a different mount point name"
									: "Station created successfully but mount point not created due to " + channelResponse.message;
							newChannel.Stream = null;
							newChannel.MountPoint = null;
							newChannel.Port = null;
							newChannel.Password = null;
							newChannel.Cid = null;
							newChannel.SSL_Port = null;
							_dbContext.ChannelDetails.Update(newChannel);

							await _dbContext.SaveChangesAsync();

							return Ok(new
							{
								Status = 200,
								Message = msg,
								Details = newChannel
							});
						}
						else
						{
							var response = new
							{
								Status = 200,
								Message = "Station and mount point created successfully",
								Details = newChannel
							};

							return Created("", response);
						}

					}
					else
					{
						newChannel.Stream = null;
						newChannel.MountPoint = null;
						newChannel.Port = null;
						newChannel.Password = null;
						newChannel.Cid = null;
						_dbContext.ChannelDetails.Update(newChannel);

						await _dbContext.SaveChangesAsync();

						var response = new
						{
							Status = 200,
							Message = "Station created successfully but mount point not created",
							Details = newChannel
						};

						return Created("", response);
					}
				}
				else
				{
					var response = new
					{
						Status = 200,
						Message = "Station created successfully",
						Details = newChannel
					};

					return Created("", response);
				}

			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}

		// POST: Update existing Channel Details by ID
		[HttpPost("UpdateChannelDetailsByIdWeb")]
		public async Task<IActionResult> UpdateChannelDetailsByIdWeb([FromForm] ChannelDetailsViewModel model)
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
				MountPointRequest payload1 = new MountPointRequest();
				string? existingStream = existingChannel.Stream;
				if (existingChannel.Stream != null && existingChannel.MountPoint != null && existingChannel.Port != null && existingChannel.Password != null && existingChannel.Cid != null && existingChannel.SSL_Port != null)
				{
					payload1.port = (int)existingChannel.Port;
					payload1.password = existingChannel.Password;
					payload1.cid = existingChannel.Cid.ToString();
					payload1.mount = existingChannel.MountPoint;
					payload1.ssl_port = (int)existingChannel.SSL_Port;
					existingStream = existingChannel.Stream;
				}
				else
				{
					payload1 = null;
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
				existingChannel.ExternalGroup = model.ExternalGroup;
				existingChannel.PingId = model.PingId;
				existingChannel.RssFeedLink = model.RssFeedLink;
				existingChannel.IsStream = true;
				existingChannel.Stream = model.Stream;
				existingChannel.MountPoint = model.MountPoint;
				existingChannel.Cid = model.Cid;
				existingChannel.Port = model.Port;
				existingChannel.Password = model.Password;
				existingChannel.SSL_Port = model.SSLPort;
				// Build ListenerUrl and StreamUrl from Link + MountPoint + Port
				string listenerUrl = "";
				string streamUrl = "";

				if (!string.IsNullOrWhiteSpace(model.Link) && !string.IsNullOrWhiteSpace(model.MountPoint))
				{
					if (Uri.TryCreate(model.Link, UriKind.Absolute, out var baseUri))
					{
						listenerUrl = $"{baseUri.Scheme}://{baseUri.Host}/{model.MountPoint}";

						if (model.Port.HasValue)
						{
							streamUrl = $"{baseUri.Scheme}://{baseUri.Host}:{model.Port}/{model.MountPoint}";
						}
					}
				}
				else if (!string.IsNullOrEmpty(model.Link))
				{
					listenerUrl = model.Link;
				}
				// Apply transformation
				existingChannel.Link = !string.IsNullOrEmpty(listenerUrl) ? listenerUrl : existingChannel.Link;
				existingChannel.StreamUrl = !string.IsNullOrEmpty(streamUrl) ? streamUrl : existingChannel.StreamUrl;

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
				// Check if the provided Port is already used by another MountPoint
				if (model.Port != null)
				{
					var portConflict = await _dbContext.ChannelDetails
						.FirstOrDefaultAsync(c => c.Port == model.Port
												  && c.ID != model.ID); // exclude the current channel itself

					if (portConflict != null)
					{
						return Ok(new
						{
							Status = 409, // Conflict
							Message = $"Port {model.Port} is already in use by mount point '{portConflict.MountPoint}'. Please use another port."
						});
					}
				}

				// Save changes to the database
				_dbContext.ChannelDetails.Update(existingChannel);
				await _dbContext.SaveChangesAsync();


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

				// Extract all device tokens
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
				if (existingChannel.MountPoint != null &&
	existingChannel.Port != null &&
	existingChannel.Password != null &&
	existingChannel.Cid != null && existingChannel.SSL_Port != null)
				{
					bool shouldUpdateMountPoint = false;

					if (payload1 != null)
					{
						shouldUpdateMountPoint = existingChannel.Stream != existingStream
							|| payload1.mount != existingChannel.MountPoint
							|| payload1.port != (int)existingChannel.Port || payload1.ssl_port != existingChannel.SSL_Port
							|| payload1.password != existingChannel.Password
							|| payload1.cid != existingChannel.Cid.ToString();

						if (shouldUpdateMountPoint)
						{
							await _generalService.DeleteMountPointAsync(payload1.mount, existingStream);
							//                     if(delResponse != null)
							//                     {
							//                         if (delResponse.status == "error")
							//                         {
							//		shouldUpdateMountPoint = false;
							//		existingChannel.Stream = existingStream;
							//		existingChannel.MountPoint = payload1.mount;
							//		existingChannel.Port = payload1.port;
							//		existingChannel.Password = payload1.password;
							//		existingChannel.Cid = (int?)Convert.ToInt32(payload1.cid);
							//		_dbContext.ChannelDetails.Update(existingChannel);
							//		await _dbContext.SaveChangesAsync();

							//		return Ok(new
							//		{
							//			Status = 200,
							//			Message = "Station updated successfully (mount point unchanged) because mount point not deleted successfully",
							//			Details = existingChannel
							//		});
							//	}
							//                     }
							//                     else
							//                     {
							//                         shouldUpdateMountPoint = false;
							//	existingChannel.Stream = existingStream;
							//	existingChannel.MountPoint = payload1.mount;
							//	existingChannel.Port = payload1.port;
							//	existingChannel.Password = payload1.password;
							//	existingChannel.Cid = (int?)Convert.ToInt32(payload1.cid);
							//	_dbContext.ChannelDetails.Update(existingChannel);
							//                         await _dbContext.SaveChangesAsync();
							//	return Ok(new
							//	{
							//		Status = 200,
							//		Message = "Station updated successfully (mount point unchanged) because mount point not deleted successfully",
							//		Details = existingChannel
							//	});
							//}
						}
					}

					if (payload1 == null || shouldUpdateMountPoint)
					{
						var mountRequest = new MountPointRequest
						{
							mount = existingChannel.MountPoint,
							port = (int)existingChannel.Port,
							password = existingChannel.Password,
							ssl_port = (int)existingChannel.SSL_Port,
							cid = existingChannel.Cid.ToString()
						};

						var channelResponse = await _generalService.CreateMountPointAsync(mountRequest, existingChannel.Stream);

						if (channelResponse != null)
						{
							if (channelResponse.status == "error")
							{
								string msg = channelResponse.message.Contains("Mountpoint already exists")
									? "Station update successfully but mount point already existed in a different station. Please try with a different mount point name"
									: "Station updated successfully but mount point not created due to " + channelResponse.message;
								if (payload1 != null)
								{
									existingChannel.Stream = existingStream;
									existingChannel.MountPoint = payload1.mount;
									existingChannel.Port = payload1.port;
									existingChannel.SSL_Port = payload1.ssl_port;
									existingChannel.Password = payload1.password;
									existingChannel.Cid = (int?)Convert.ToInt32(payload1.cid);
									_dbContext.ChannelDetails.Update(existingChannel);

								}
								else
								{
									existingChannel.Stream = null;
									existingChannel.MountPoint = null;
									existingChannel.Port = null;
									existingChannel.Password = null;
									existingChannel.SSL_Port = null;
									existingChannel.Cid = null;
									_dbContext.ChannelDetails.Update(existingChannel);

								}
								await _dbContext.SaveChangesAsync();

								return Ok(new
								{
									Status = 200,
									Message = msg,
									Details = existingChannel
								});
							}
							else
							{

								return Ok(new
								{
									Status = 200,
									Message = "Station and mount point created successfully",
									Details = existingChannel
								});
							}
						}
						else
						{
							if (payload1 != null)
							{
								existingChannel.Stream = existingStream;
								existingChannel.MountPoint = payload1.mount;
								existingChannel.Port = payload1.port;
								existingChannel.Password = payload1.password;
								existingChannel.Cid = (int?)Convert.ToInt32(payload1.cid);
								_dbContext.ChannelDetails.Update(existingChannel);

							}
							else
							{
								existingChannel.Stream = null;
								existingChannel.MountPoint = null;
								existingChannel.Port = null;
								existingChannel.Password = null;
								existingChannel.Cid = null;
								_dbContext.ChannelDetails.Update(existingChannel);

							}
							await _dbContext.SaveChangesAsync();

							return Ok(new
							{
								Status = 200,
								Message = "Station updated successfully but mount point not created",
								Details = existingChannel
							});
						}
					}
					else
					{
						// No change detected, no update needed
						return Ok(new
						{
							Status = 200,
							Message = "Station updated successfully (mount point unchanged)",
							Details = existingChannel
						});
					}
				}
				else
				{
					return Ok(new
					{
						Status = 200,
						Message = "Station updated successfully",
						Details = existingChannel
					});
				}




				//success response

			}
			catch (Exception ex)
			{

				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		[HttpPost("DeleteChannelDetailsByIdWeb")]
		public async Task<IActionResult> DeleteChannelDetailsByIdWeb([FromQuery] int Id)
		{
			if (Id == null || Id <= 0)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				// Find the channel by ID
				var channel = await _dbContext.ChannelDetails.FindAsync(Id);
				if (channel == null)
				{
					var errorResponse = _errorResponseService.CreateErrorResponse(404, "Channel not found");
					return NotFound(errorResponse);
				}
				string mountPoint = channel.MountPoint == null ? "" : channel.MountPoint;
				// Set IsActive to false
				channel.IsActive = false;
				// Update the channel in the database
				_dbContext.ChannelDetails.Update(channel);
				await _dbContext.SaveChangesAsync();
				var activeUsers = await _dbContext.UserDeviceTokens
												  .Where(u => u.IsActive == true && u.IsNotification == true)
												  .ToListAsync();
				if (!string.IsNullOrEmpty(mountPoint))
				{
					await _generalService.DeleteMountPointAsync(mountPoint, channel.Stream);
				}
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

				var response = new
				{
					StatusCode = 200,
					Message = "Station deleted successfully"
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
		[HttpPost("CreateScheduleMultiple")]
		public async Task<IActionResult> CreateScheduleMultiple([FromForm] ChannelSchedulerAddRequestMultiple model)
		{
			if (model == null || model.UserId <= 0 || model.ChannelSchedulerTime == null || !model.ChannelSchedulerTime.Any())
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}

			try
			{
				List<ChannelScheduler> toDeleteSch = await _dbContext.ChannelScheduler.Where(x => x.UserId == model.UserId).ToListAsync();
				if (toDeleteSch != null && toDeleteSch.Count > 0)
				{
					_dbContext.RemoveRange(toDeleteSch);
					await _dbContext.SaveChangesAsync();
				}
				var schedulesToAdd = new List<ChannelScheduler>();
				foreach (var scheduleTime in model.ChannelSchedulerTime)
				{

					schedulesToAdd.Add(new ChannelScheduler
					{
						ChannelId = scheduleTime.ChannelId,
						UserId = model.UserId,
						IpAddress = model.IpAddress,
						StartTime = scheduleTime.StartTime,
						EndTime = scheduleTime.EndTime,
						ScheduleDay = scheduleTime.ScheduleDay,
						ScheduleDayName = scheduleTime.ScheduleDayName,
					});


				}

				// Add new schedules
				_dbContext.ChannelScheduler.AddRange(schedulesToAdd);
				await _dbContext.SaveChangesAsync();


				var response = new
				{
					Status = 200,
					Message = "Channel schedules created/updated successfully"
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
		[HttpPost("GetScheduleMultiple")]
		public async Task<IActionResult> GetScheduleMultiple([FromForm] int channelId, [FromForm] int userId)
		{
			if (channelId == null || userId == null)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(400, "Invalid request");
				return BadRequest(errorResponse);
			}
			try
			{
				var checkByUserAndChannel = await _dbContext.ChannelScheduler.Where(x => x.UserId == userId && x.ChannelId == channelId).ToListAsync();
				if (checkByUserAndChannel.Count > 0)
				{
					var response = new
					{
						Status = 200,
						Message = "Channel schedules found successfully",
						Details = checkByUserAndChannel
					};
					return Ok(response);

				}
				else
				{
					var response = new
					{
						Status = 200,
						Message = "Channel schedules not found successfully",
					};
					return Ok(response);
				}


			}
			catch (Exception ex)
			{
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}


		[HttpGet("FetchTrackAlbumArt")]
		public async Task<IActionResult> FetchTrackAlbumArt(string artist, string title)
		{
			var key = $"{artist}~{title}";
			Console.WriteLine($"Fetching for Artist: {artist}, Title: {title}");

			//if (_errorCache.TryGetValue(key, out bool hadError) && hadError)
			//{

			//}
			Console.WriteLine($"Skipping fetch for {key} due to previous error");
			// return Ok(LogoImage);
			try
			{
				string normalizedArtist = NormalizeText(artist);
				string normalizedTitle = NormalizeText(title);
				string searchTerm = $"{normalizedArtist} {normalizedTitle}";
				string itunesUrl = $"https://itunes.apple.com/search?term={UrlEncoder.Default.Encode(searchTerm)}&entity=album&limit=1";

				Console.WriteLine($"Calling iTunes API - URL: {itunesUrl}");

				HttpResponseMessage response = await _httpClient.GetAsync(itunesUrl);
				if (!response.IsSuccessStatusCode)
				{
					Console.WriteLine($"Error from iTunes - Status: {response.StatusCode}");
					//_errorCache[key] = true;
					return Ok(LogoImage);
				}

				using var contentStream = await response.Content.ReadAsStreamAsync();
				var json = await JsonDocument.ParseAsync(contentStream);

				if (json.RootElement.TryGetProperty("results", out JsonElement results) && results.GetArrayLength() > 0)
				{
					string imageUrl = results[0].GetProperty("artworkUrl100").GetString();
					if (!string.IsNullOrEmpty(imageUrl))
					{
						string highResUrl = imageUrl.Replace("100x100", "600x600");
						Console.WriteLine($"Found image URL: {highResUrl}");
						//_errorCache[key] = false;
						return Ok(highResUrl);
					}
				}

				Console.WriteLine("No image found, returning logo");
				//_errorCache[key] = false;
				return Ok(LogoImage);
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error fetching track album art - {ex.Message}");
				//_errorCache[key] = true;
				return Ok(LogoImage);
			}
		}
		[HttpPost("GetNodePingState")]
		public async Task<IActionResult> GetNodePingState([FromBody] SingleIntRequest model, CancellationToken cancellationToken)
		{

			ResponseData rEntity = new ResponseData();
			rEntity.StatusCode = 201;
			rEntity.Message = "Tracks not found";

			try
			{
				ClockStatus clockStatus = new ClockStatus();
				ChannelDetails details = await _dbContext.ChannelDetails.Where(x => x.ID == model.Id).FirstOrDefaultAsync();
				if (details != null)
				{
					clockStatus = await GetClockStatusAsync(details);
					rEntity.StatusCode = 200;
					rEntity.Message = "Status Fetched Successfully";
					rEntity.Details = clockStatus;
				}
				return StatusCode(rEntity.StatusCode, rEntity);

			}
			catch (Exception ex)
			{
				return StatusCode(500, $"Error: {ex.Message}");
			}
		}
		[AllowAnonymous]
		[HttpPost("GetChannelDataClock")]
		public async Task<IActionResult> GetChannelDataClock([FromForm] IntRequestList model, CancellationToken cancellationToken)
		{
			try
			{
				ResponseData responseData = new ResponseData();
				responseData.StatusCode = 201;
				responseData.Details = "";
				responseData.Message = "Channel details not found";

				var channels = await _dbContext.ChannelDetails
									.Where(x => model.Ids.Contains(x.ID) && x.IsActive == true)
									.ToListAsync();
				var tasks = channels.Select(async item =>
				{
					try
					{
						var clockStatus = await GetClockStatusAsync(item);
						var (currentListeners, peakListeners) = await GetListenerCountAsync(item, cancellationToken);

						return new ClockChannelData
						{
							ChannelId = item.ID,
							ChannelName = item.ChannelName,
							EncoderStatus = clockStatus.EncoderStatus,
							MetaDataStatus = clockStatus.MetaStatus,
							CurrentListenerCount = currentListeners,
							PeakListenerCount = peakListeners,
							Logo = GetImageUrl(item.Logo),
							Link = item.Link,
							MountPoint = item.MountPoint
						};
					}
					catch (Exception ex)
					{
						// Log error with station ID

						// Optionally return a placeholder/fallback:
						return new ClockChannelData
						{
							ChannelId = item.ID,
							ChannelName = item.ChannelName,
							EncoderStatus = false,
							MetaDataStatus = false,
							CurrentListenerCount = 0,
							PeakListenerCount = 0,
							Logo = GetImageUrl(item.Logo),
							Link = item.Link,
							MountPoint = item.MountPoint
						};
					}
				});

				var clockChannelData = await Task.WhenAll(tasks);
				responseData.StatusCode = 200;
				responseData.Message = "Status Fetched Successfully";
				responseData.Details = clockChannelData;
				return StatusCode(responseData.StatusCode, responseData);


			}
			catch (Exception ex)
			{
				return StatusCode(500, new
				{
					Message = ex.Message,
					Inner = ex.InnerException?.Message,
					Stack = ex.StackTrace
				});
			}
		}

		[AllowAnonymous]
		[HttpPost("GetAllChannelDataClock")]
		public async Task<IActionResult> GetAllChannelDataClock(CancellationToken cancellationToken)
		{
			var channels = await _dbContext.ChannelDetails
								.Where(x => x.IsActive)
								.ToListAsync(cancellationToken);

			var tasks = channels.Select(async item =>
			{
				try
				{
					var clockStatus = await GetClockStatusAsync(item);
					var (currentListeners, peakListeners) = await GetListenerCountAsync(item, cancellationToken);

					return new ClockChannelData
					{
						ChannelId = item.ID,
						ChannelName = item.ChannelName,
						EncoderStatus = clockStatus.EncoderStatus,
						MetaDataStatus = clockStatus.MetaStatus,
						CurrentListenerCount = currentListeners,
						PeakListenerCount = peakListeners,
						Logo = GetImageUrl(item.Logo),
						Link = item.Link,
						MountPoint = item.MountPoint
					};
				}
				catch (Exception ex)
				{
					// Log error with station ID

					// Optionally return a placeholder/fallback:
					return new ClockChannelData
					{
						ChannelId = item.ID,
						ChannelName = item.ChannelName,
						EncoderStatus = false,
						MetaDataStatus = false,
						CurrentListenerCount = 0,
						PeakListenerCount = 0,
						Logo = GetImageUrl(item.Logo),
						Link = item.Link,
						MountPoint = item.MountPoint
					};
				}
			});

			var clockChannelData = await Task.WhenAll(tasks);

			return StatusCode(200, new
			{
				StatusCode = 200,
				Message = "Status Fetched Successfully",
				Details = clockChannelData
			});
		}
		[AllowAnonymous]
		[HttpGet("GetStationId")]
		public async Task<IActionResult> GetStationId([FromQuery] string ChannelName)
		{
			var response = new ResponseData();
			try
			{
				response.StatusCode = 201;
				response.Message = "Station not found";
				int Id = await _dbContext.ChannelDetails.Where(x => x.ChannelName.ToLower() == ChannelName).Select(x => x.ID).FirstOrDefaultAsync();
				if (Id > 0)
				{
					response.StatusCode = 200;
					response.Message = "Station found successfully";
					response.Details = Id;
				}
				return StatusCode(response.StatusCode, response);
			}
			catch (Exception ex)
			{
				response.StatusCode = 500;
				response.Message = ex.Message;
				return StatusCode(response.StatusCode, response);
			}
		}
		[HttpPost("GetSelectedChannelWeb")]
		public async Task<ActionResult> GetSelectedChannelWeb([FromBody] List<int>? id)
		{
			try
			{
				var channelQuery = _dbContext.ChannelDetails.Where(c => c.IsActive);
				if (id != null && id.Count > 0)
				{
					channelQuery = channelQuery.Where(c => id.Contains(c.ID));
				}

				var channelList = await channelQuery.ToListAsync();

				if (channelList != null && channelList.Count > 0)
				{
					return Ok(new ResponseData
					{
						StatusCode = 200,
						Message = "Channels Found Successfully",
						Details = channelList
					});
				}
				else
				{
					return StatusCode(201, new ResponseData
					{
						StatusCode = 201,
						Message = "No Channels Found",
						Details = null
					});
				}
			}
			catch (Exception ex)
			{
				LogToFile($"Error in GetSelectedChannelWeb: {ex.Message}\nStackTrace: {ex.StackTrace}");
				var errorResponse = _errorResponseService.CreateErrorResponse(500, "Internal Server Error: " + ex.Message);
				return StatusCode(500, errorResponse);
			}
		}
		private string NormalizeText(string text)
		{
			return text?.Trim().ToLowerInvariant() ?? string.Empty;
		}

		private async Task<ClockStatus> GetClockStatusAsync(ChannelDetails details)
		{
			ClockStatus clockStatus = new ClockStatus();
			if (!string.IsNullOrEmpty(details.PingId))
			{
				var apiKey = _configuration["NodePing:apiKey"];
				var baseUrl = _configuration["NodePing:baseUrl"];
				var url = $"{baseUrl}{details.PingId}";

				var byteArray = Encoding.ASCII.GetBytes($"{apiKey}:");
				_httpClient.DefaultRequestHeaders.Authorization =
					new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

				var response = await _httpClient.GetAsync(url);
				if (!response.IsSuccessStatusCode)
				{
					clockStatus.EncoderStatus = false;
				}

				var content = await response.Content.ReadAsStringAsync();
				using var doc = JsonDocument.Parse(content);

				if (doc.RootElement.TryGetProperty("state", out var stateElement))
				{
					int state = stateElement.GetInt32();
					clockStatus.EncoderStatus = state == 1 ? true : false;
				}

			}
			if (!Uri.TryCreate(details.Link, UriKind.Absolute, out var uri) ||
		   (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
			{
				clockStatus.MetaStatus = false;
			}

			using (HttpClient client = new HttpClient())
			{
				client.DefaultRequestHeaders.Add("Icy-MetaData", "1"); // Request ICY metadata

				using (var response = await client.GetAsync(details.Link, HttpCompletionOption.ResponseHeadersRead))
				{
					if (!response.IsSuccessStatusCode)
					{
						clockStatus.MetaStatus = false;
					}

					// Check if the server supports ICY metadata
					if (response.Headers.Contains("icy-metaint"))
					{
						int metaInt = int.Parse(response.Headers.GetValues("icy-metaint").First());
						var metadata = await ReadStreamClockMetadataAsync(client, details.Link, metaInt);
						if (metadata.TryGetValue("Artist", out var artist) &&
metadata.TryGetValue("Title", out var title) &&
metadata.TryGetValue("Album", out var album))
						{
							if (artist == "Unknown Artist" && title == "Unknown Title" && album == "Unknown Album")
							{
								clockStatus.MetaStatus = false;
							}
							else
							{
								clockStatus.MetaStatus = true;
							}
						}
						else
						{
							clockStatus.MetaStatus = false;
						}

					}
					else
					{
						clockStatus.MetaStatus = false;
					}
				}
			}
			return clockStatus;
		}
		private async Task<(int CurrentListeners, int PeakListeners)> GetListenerCountAsync(ChannelDetails item, CancellationToken cancellationToken)
		{
			try
			{
				if (string.IsNullOrWhiteSpace(item.Link) || !Uri.TryCreate(item.Link, UriKind.Absolute, out var streamUri))
					return (0, 0);

				string baseUrl = $"{streamUri.Scheme}://{streamUri.Host}";
				string statusUrl = $"{baseUrl}:{streamUri.Port}/status-json.xsl";

				var response = await _httpClient.GetAsync(statusUrl, cancellationToken);
				if (!response.IsSuccessStatusCode)
					return (0, 0);

				var json = await response.Content.ReadAsStringAsync(cancellationToken);
				using JsonDocument doc = JsonDocument.Parse(json);

				if (!doc.RootElement.TryGetProperty("icestats", out var icestats))
					return (0, 0);

				if (!icestats.TryGetProperty("source", out var sourceElement))
					return (0, 0);

				if (sourceElement.ValueKind == JsonValueKind.Array)
				{
					foreach (var mount in sourceElement.EnumerateArray())
					{
						if (mount.TryGetProperty("listenurl", out var listenUrlProp) &&
							string.Equals(listenUrlProp.GetString(), item.Link, StringComparison.OrdinalIgnoreCase))
						{
							return (
								mount.GetProperty("listeners").GetInt32(),
								mount.GetProperty("listener_peak").GetInt32()
							);
						}
					}
				}
				else if (sourceElement.ValueKind == JsonValueKind.Object)
				{
					if (sourceElement.TryGetProperty("listenurl", out var listenUrlProp))
					{
						return (
							sourceElement.GetProperty("listeners").GetInt32(),
							sourceElement.GetProperty("listener_peak").GetInt32()
						);
					}
				}
			}
			catch
			{

			}
			return (0, 0);
		}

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

		private async Task<Dictionary<string, string>> ReadStreamClockMetadataAsync(HttpClient client, string url, int metaInt)
		{
			using var stream = await client.GetStreamAsync(url);

			byte[] buffer = new byte[metaInt];
			int totalRead = 0;

			// Step 1: Read audio bytes (metaInt)
			while (totalRead < metaInt)
			{
				int read = await stream.ReadAsync(buffer, totalRead, metaInt - totalRead);
				if (read == 0) break; // Stream ended unexpectedly
				totalRead += read;
			}

			// Step 2: Read 1 byte for metadata length
			int metaLenByte = stream.ReadByte();
			if (metaLenByte <= 0) return new Dictionary<string, string> { { "Message", "No metadata available in stream." } };

			int metadataLength = metaLenByte * 16;
			if (metadataLength == 0) return new Dictionary<string, string> { { "Message", "Empty metadata block." } };

			byte[] metaBuffer = new byte[metadataLength];
			int metaRead = 0;
			while (metaRead < metadataLength)
			{
				int read = await stream.ReadAsync(metaBuffer, metaRead, metadataLength - metaRead);
				if (read == 0) break;
				metaRead += read;
			}

			if (metaRead == metadataLength)
			{
				string metadata = Encoding.UTF8.GetString(metaBuffer);
				return ParseStreamMetadata(metadata);
			}

			return new Dictionary<string, string> { { "Message", "Failed to read complete metadata." } };
		}
		[HttpGet("GetStreamUrlForMount")]
		public async Task<IActionResult> GetStreamUrlForMount([FromQuery] string mountPoint)
		{
			if (string.IsNullOrWhiteSpace(mountPoint))
			{
				return BadRequest("MountPoint is required.");
			}

			var channel = await _dbContext.ChannelDetails.Where(c => c.MountPoint == mountPoint && c.IsActive).FirstOrDefaultAsync();

			if (channel == null)
			{
				return NotFound($"No active channels found for mountPoint '{mountPoint}'");
			}

			return Ok(new
			{
				MountPoint = mountPoint,
				StreamUrls = channel.StreamUrl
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





		[HttpGet("GetStartupAd")]

		public async Task<IActionResult> GetStartupAd()

		{

			try

			{

				var ad = await _dbContext.StartupAds

										 .Where(x => x.IsActive)

										 .FirstOrDefaultAsync();

				if (ad == null)

				{

					return Ok(new

					{

						StatusCode = 404,

						Message = "No Startup Ad found",

						Details = (object)null

					});

				}

				var response = new

				{

					ID = ad.Id,

					AdLink = ad.AdLink,

					AdBannerUrl = GetImageUrl(ad.AdBanner),

					IsActive = ad.IsActive,

					CreatedAt = ad.CreatedAt,

					UpdatedAt = ad.UpdatedAt

				};

				return Ok(new

				{

					StatusCode = 200,

					Message = "Startup Ad fetched successfully",

					Details = response

				});

			}

			catch (Exception ex)

			{

				return StatusCode(500, new

				{

					Status = 500,

					Message = "Internal Server Error: " + ex.Message,

					Details = (object)null

				});

			}

		}
        [HttpGet("GetStationIdOrMountPoint")]
        public async Task<IActionResult> GetStationIdOrMountPoint([FromQuery] string? mountPoint, [FromQuery] int? stationId)
        {
            try
            {
                if (string.IsNullOrEmpty(mountPoint) && stationId<=0)
                {
                    return BadRequest("Please provide either MountPoint or StationId.");
                }

                if (!string.IsNullOrEmpty(mountPoint))
                {
                    var channel = await _dbContext.ChannelDetails
                        .Where(x => x.MountPoint == mountPoint && x.IsActive)
                        .Select(x => new { x.ID, x.ChannelName, x.MountPoint })
                        .FirstOrDefaultAsync();

                    if (channel == null)
                       return StatusCode(201, new
					   {
                           Message = "Not Found",
                           MountPoint = mountPoint,
                           StationId = 0,
                           ChannelName = ""

					   });

                    return Ok(new
                    {
                        Message = "Success",
                        MountPoint = channel.MountPoint,
                        StationId = channel.ID,
                        ChannelName = channel.ChannelName
                    });
                }

                if (stationId>0)
                {
                    var channel = await _dbContext.ChannelDetails
                        .Where(x => x.ID == stationId && x.IsActive)
                        .Select(x => new { x.ID, x.ChannelName, x.MountPoint })
                        .FirstOrDefaultAsync();

                    if (channel == null)
                        return StatusCode(201, new
                        {
                            Message = "Not Found",
                            MountPoint = "",
                            StationId = stationId,
                            ChannelName = ""

                        });

                    return Ok(new
                    {
                        Message = "Success",
                        MountPoint = channel.MountPoint,
                        StationId = channel.ID,
                        ChannelName = channel.ChannelName
                    });
                }

                return BadRequest("Invalid request.");
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error: {ex.Message}");
            }
        }


    }





}


