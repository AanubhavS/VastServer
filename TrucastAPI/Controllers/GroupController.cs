using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class GroupController : ControllerBase
    {

        private readonly TruCastContext _dbContext;
        private readonly IConfiguration _configuration;
        private IWebHostEnvironment _hostEnvironment;
        public GroupController(TruCastContext dbContext, IConfiguration configuration,IWebHostEnvironment hostEnvironment)
        {
            _dbContext = dbContext;
            _configuration = configuration;
            _hostEnvironment = hostEnvironment;
        }

        // -----------------------------
        // COMMON RESPONSE METHOD
        // -----------------------------
        private IActionResult BuildResponse(int status, string message, object details = null)
        {
            return StatusCode(status, new ResponseData
            {
                StatusCode = status,
                Message = message,
                Details = details,
                Token = string.Empty
            });
        }


        // ------------------------------------------------------------
        // CREATE GROUP
        // ------------------------------------------------------------
        [HttpPost("CreateGroup")]
        public async Task<IActionResult> CreateGroup([FromForm] GroupCreateDto dto, IFormFile? iconFile)
        {
            if (!ModelState.IsValid)
                return BuildResponse(400, "Invalid request");

            try
            {
                var getUser = await _dbContext.UserDetails
                    .FirstOrDefaultAsync(x => x.UserId == dto.UserId);

                if (getUser == null || getUser.UserRole != 1)
                    return BuildResponse(400, "Invalid User");

                bool exists = await _dbContext.Groups
                    .AnyAsync(x => x.Name.ToLower() == dto.Name.ToLower() && x.IsActive);

                if (exists)
                    return BuildResponse(400, "Group name already exists");

                // Save image file
                string savedPath = await SaveImage(iconFile);

                var group = new Group
                {
                    Name = dto.Name.Trim(),
                    Description = dto.Description?.Trim(),
                    Icon = savedPath,         // Save relative path only
                    CreatedBy = getUser.Id,
                    CreatedAt = DateTime.UtcNow,
                    IsActive = true
                };

                _dbContext.Groups.Add(group);
                await _dbContext.SaveChangesAsync();

                return BuildResponse(200, "Group created successfully", group);
            }
            catch (Exception ex)
            {
                return BuildResponse(500, ex.Message);
            }
        }



        // ------------------------------------------------------------
        // UPDATE GROUP
        // ------------------------------------------------------------
        [HttpPost("UpdateGroup")]
        public async Task<IActionResult> UpdateGroup([FromForm] GroupUpdateDto dto, IFormFile? iconFile)
        {
            if (!ModelState.IsValid)
                return BuildResponse(400, "Invalid data");

            try
            {
                var getUser = await _dbContext.UserDetails
                    .FirstOrDefaultAsync(x => x.UserId == dto.UserId);

                if (getUser == null || getUser.UserRole != 1)
                    return BuildResponse(400, "Invalid User");

                var group = await _dbContext.Groups
                    .FirstOrDefaultAsync(x => x.Id == dto.Id && x.IsActive);

                if (group == null)
                    return BuildResponse(400, "Group not found");

                // Duplicate check
                bool duplicate = await _dbContext.Groups
                    .AnyAsync(x => x.Name.ToLower() == dto.Name.ToLower()
                                   && x.Id != dto.Id
                                   && x.IsActive);

                if (duplicate)
                    return BuildResponse(400, "Another group with this name exists");

                // Handle icon upload
                if (iconFile != null)
                    group.Icon = await SaveImage(iconFile);

                group.Name = dto.Name.Trim();
                group.Description = dto.Description?.Trim();
                group.UpdatedBy = getUser.Id;
                group.UpdatedAt = DateTime.UtcNow;

                await _dbContext.SaveChangesAsync();

                return BuildResponse(200, "Group updated successfully");
            }
            catch (Exception ex)
            {
                return BuildResponse(500, ex.Message);
            }
        }



        // ------------------------------------------------------------
        // DELETE GROUP (SOFT DELETE)
        // ------------------------------------------------------------
        [HttpPost("DeleteGroup")]
        public async Task<IActionResult> DeleteGroup([FromBody] GroupDeleteDto dto)
        {
            if (dto == null || dto.Id <= 0)
                return BuildResponse(400, "Invalid request");

            try
            {
                var getUser = await _dbContext.UserDetails.Where(x => x.UserId == dto.UserId).FirstOrDefaultAsync();
                if (getUser == null || (getUser.UserRole != 1))
                {

                    return BuildResponse(400, "Invalid User");
                }
                var group = await _dbContext.Groups
                    .FirstOrDefaultAsync(x => x.Id == dto.Id && x.IsActive);

                if (group == null)
                    return BuildResponse(400, "Group not found");

                group.IsActive = false;
                group.UpdatedAt = DateTime.UtcNow;
                group.UpdatedBy = getUser.Id;
                var getchnnale = await _dbContext.GroupChannels.Where(x => x.GroupId == group.Id).ToListAsync();
                if (getchnnale.Count > 0)
                {
                    _dbContext.GroupChannels.RemoveRange(getchnnale);
                }
                await _dbContext.SaveChangesAsync();

                return BuildResponse(200, "Group deleted successfully");
            }
            catch (Exception ex)
            {

                return BuildResponse(500, ex.Message);
            }
        }

        // ------------------------------------------------------------
        // GET ALL GROUPS
        // ------------------------------------------------------------
        [HttpGet("GetAllGroups")]
        public async Task<IActionResult> GetAllGroups()
        {
            try
            {
                string baseUrl = $"{Request.Scheme}://{Request.Host}/";
                var groups = await _dbContext.Groups
                    .Where(x => x.IsActive)
                    .OrderByDescending(x => x.CreatedAt)
                    .Select(x => new GroupResponseDto
                    {
                        Id = x.Id,
                        Name = x.Name,
                        Description = x.Description,
                        Icon = x.Icon != null ? baseUrl + x.Icon : null,
                        CreatedAt = x.CreatedAt
                    })
                    .ToListAsync();

                if (groups == null || groups.Count == 0)
                    return BuildResponse(200, "No groups found", groups);

                return BuildResponse(200, "Groups fetched successfully", groups);
            }
            catch (Exception ex)
            {
                var list = new List<GroupResponseDto>();
                return BuildResponse(500, ex.Message, list);
            }
        }



        // ------------------------------------------------------------
        // GET GROUP BY ID
        // ------------------------------------------------------------
        [HttpGet("{id}")]
        public async Task<IActionResult> GetGroupById(int id)
        {
            try
            {
                string baseUrl = $"{Request.Scheme}://{Request.Host}/";

                var group = await _dbContext.Groups
                    .Where(x => x.Id == id && x.IsActive)
                    .Select(x => new GroupResponseDto
                    {
                        Id = x.Id,
                        Name = x.Name,
                        Description = x.Description,
                        Icon = x.Icon != null ? baseUrl + x.Icon : null,
                        CreatedAt = x.CreatedAt
                    })
                    .FirstOrDefaultAsync();

                if (group == null)
                    return BuildResponse(200, "Group not found");

                return BuildResponse(200, "Group details fetched successfully", group);
            }
            catch (Exception ex)
            {
                return BuildResponse(500, ex.Message);
            }
        }



        // ------------------------------------------------------------
        // ADD CHANNELS TO GROUP
        // ------------------------------------------------------------
        [HttpPost("AddChannelsToGroup")]
        public async Task<IActionResult> AddChannelsToGroup([FromBody] AddChannelToGroupDto dto)
        {
            if (dto.Channels == null || dto.Channels.Count == 0)
                return BuildResponse(400, "No channels provided");

            try
            {
                // Check group
                var group = await _dbContext.Groups.FirstOrDefaultAsync(g => g.Id == dto.GroupId && g.IsActive);
                if (group == null)
                    return BuildResponse(400, "Group not found");

                // Check if this group already has ANY channels
                bool groupHasChannels = await _dbContext.GroupChannels
                    .AnyAsync(gc => gc.GroupId == dto.GroupId);

                bool firstChannelAssigned = false;

                foreach (var item in dto.Channels)
                {
                    // Validate channel
                    bool channelExists = await _dbContext.ChannelDetails.AnyAsync(c => c.ID == item.ChannelId);
                    if (!channelExists)
                        return BuildResponse(400, $"ChannelId {item.ChannelId} does not exist");

                    // Skip if already mapped
                    bool exists = await _dbContext.GroupChannels
                        .AnyAsync(gc => gc.GroupId == dto.GroupId && gc.ChannelId == item.ChannelId);

                    if (exists)
                        continue;

                    bool isStartup = false;

                    // AUTO ASSIGN STARTUP ONLY IF GROUP HAS NO CHANNELS
                    if (!groupHasChannels && !firstChannelAssigned)
                    {
                        isStartup = true;
                        firstChannelAssigned = true;
                    }

                    // Add channel to group
                    _dbContext.GroupChannels.Add(new GroupChannel
                    {
                        GroupId = dto.GroupId,
                        ChannelId = item.ChannelId,
                        Is_Startup = isStartup,
                        CreatedAt = DateTime.UtcNow
                    });
                }

                await _dbContext.SaveChangesAsync();
                return BuildResponse(200, "Channels added successfully");
            }
            catch
            {
                return BuildResponse(500, "Error while adding channels");
            }
        }

        [HttpPost("SetStartupChannel")]
        public async Task<IActionResult> SetStartupChannel([FromBody] SetStartupDto dto)
        {
            try
            {
                // Check mapping exists
                var mapping = await _dbContext.GroupChannels
                    .FirstOrDefaultAsync(gc => gc.GroupId == dto.GroupId && gc.ChannelId == dto.ChannelId);

                if (mapping == null)
                    return BuildResponse(400, "Channel is not added in this group");

                // Remove old startup
                var oldStartup = await _dbContext.GroupChannels
                    .Where(gc => gc.GroupId == dto.GroupId && gc.Is_Startup)
                    .ToListAsync();

                foreach (var item in oldStartup)
                    item.Is_Startup = false;

                // Set new startup
                mapping.Is_Startup = true;

                await _dbContext.SaveChangesAsync();
                return BuildResponse(200, "Startup channel set successfully");
            }
            catch
            {
                return BuildResponse(500, "Error while setting startup channel");
            }
        }
        [HttpGet("GetGroupChannels/{groupId}")]
        public async Task<IActionResult> GetGroupChannels(int groupId)
        {
            try
            {
                // Fetch group
                var group = await _dbContext.Groups
                    .Where(g => g.Id == groupId && g.IsActive)
                    .Select(g => new GroupResponseDto
                    {
                        Id = g.Id,
                        Name = g.Name,
                        Description = g.Description,
                        Icon = g.Icon,
                        CreatedAt = g.CreatedAt
                    })
                    .FirstOrDefaultAsync();

                if (group == null)
                    return BuildResponse(400, "Group not found");

                // Fetch channels with ALL details
                var channels = await _dbContext.GroupChannels
                    .Where(gc => gc.GroupId == groupId)
                    .Join(
                        _dbContext.ChannelDetails,
                        gc => gc.ChannelId,
                        c => c.ID,
                        (gc, c) => new FullChannelDetailsDto
                        {
                            ChannelId = c.ID,
                            ChannelName = c.ChannelName,
                            Description = c.Description,
                            Link = c.Link,
                            Logo = c.Logo,
                            Banner = c.Banner,
                            YoutubeLink = c.YoutubeLink,
                            InstagramLink = c.InstagramLink,
                            FacebookLink = c.FacebookLink,
                            SnapchatLink = c.SnapchatLink,
                            TwitterLink = c.TwitterLink,
                            IsActive = c.IsActive,
                            CreatedAt = c.CreatedAt,
                            ArtistName = c.ArtistName,
                            TitleName = c.TitleName,
                            PlayerLogo = c.PlayerLogo,
                            AdBannerLeft = c.AdBannerLeft,
                            AdBannerRight = c.AdBannerRight,
                            StreamId = c.StreamId,
                            AdLink = c.AdLink,
                            TopBarColor = c.TopBarColor,
                            FooterColor = c.FooterColor,
                            BodyColor1 = c.BodyColor1,
                            BodyColor2 = c.BodyColor2,
                            ArtistBG = c.ArtistBG,
                            AdBG = c.AdBG,
                            ListColor = c.ListColor,
                            AlbumFontColor = c.AlbumFontColor,
                            ArtistFontColor = c.ArtistFontColor,
                            ListHeadingColor = c.ListHeadingColor,
                            PlayerBackColor = c.PlayerBackColor,
                            PlayerAlbumColor = c.PlayerAlbumColor,
                            PlayerArtistColor = c.PlayerArtistColor,
                            TikTokLink = c.TikTokLink,
                            ZipCode = c.ZipCode,
                            TopBarIconColor = c.TopBarIconColor,
                            ExternalGroup = c.ExternalGroup,
                            RssFeedLink = c.RssFeedLink,
                            PingId = c.PingId,
                            IsStream = c.IsStream,
                            Stream = c.Stream,
                            MountPoint = c.MountPoint,
                            Password = c.Password,
                            Port = c.Port,
                            Cid = c.Cid,
                            StreamUrl = c.StreamUrl,
                            ContestImage = c.ContestImage,
                            ContestEmail = c.ContestEmail,
                            ContestLink = c.ContestLink,
                            Callletters = c.Callletters,
                            SSL_Port = c.SSL_Port,

                            IsStartup = gc.Is_Startup
                        })
                    .ToListAsync();

                if (channels.Count == 0)
                {
                    return BuildResponse(200, "No channels found in this group", new
                    {
                        group,
                        channels = new List<FullChannelDetailsDto>()
                    });
                }

                return BuildResponse(200, "Group channels fetched successfully", new
                {
                    group,
                    channels
                });
            }
            catch
            {
                return BuildResponse(500, "Error while fetching channels");
            }
        }
        [HttpPost("RemoveChannelFromGroup")]
        public async Task<IActionResult> RemoveChannelFromGroup([FromBody] RemoveChannelDto dto)
        {
            try
            {
                if (dto.GroupId <= 0 || dto.ChannelId <= 0)
                    return BuildResponse(400, "Invalid request");

                var mapping = await _dbContext.GroupChannels
                    .FirstOrDefaultAsync(gc => gc.GroupId == dto.GroupId && gc.ChannelId == dto.ChannelId);

                if (mapping == null)
                    return BuildResponse(400, "Channel not found in this group");

                bool wasStartup = mapping.Is_Startup;

                _dbContext.GroupChannels.Remove(mapping);
                await _dbContext.SaveChangesAsync();

                // If the removed channel was startup → reassign a new one if any remaining
                if (wasStartup)
                {
                    var nextChannel = await _dbContext.GroupChannels
                        .Where(gc => gc.GroupId == dto.GroupId)
                        .OrderBy(gc => gc.CreatedAt)
                        .FirstOrDefaultAsync();

                    if (nextChannel != null)
                    {
                        nextChannel.Is_Startup = true;
                        await _dbContext.SaveChangesAsync();
                    }
                }

                return BuildResponse(200, "Channel removed successfully");
            }
            catch (Exception ex)
            {
                return BuildResponse(500, "Error while removing channel: " + ex.Message);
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

    }
}
