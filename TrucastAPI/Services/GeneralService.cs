using Microsoft.EntityFrameworkCore;
using Newtonsoft.Json.Linq;
using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Reflection.Emit;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Xml.Linq;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
using TrueCastMobileAPI.ViewModel;

namespace TrueCastMobileAPI.Services
{
    public class GeneralService
    {
        private readonly TruCastContext _dbContext;
        private readonly HttpClient _httpClient;
        private readonly string _apiKey = "29e966db3191834ca5b222ca6910b0b6";

        public string EmailMessage { get; set; }

        public GeneralService(TruCastContext dbContext, HttpClient httpClient)
        {
            _dbContext = dbContext;
            _httpClient = httpClient;
        }
        public int GetRoleID(string roleName)
        {
            int roleID = 0;
            var getRole = _dbContext.UserRoles.Where(x => x.Role.ToLower() == roleName.ToLower()).FirstOrDefault();
            if (getRole != null)
            {
                roleID = getRole.Id;
            }
            return roleID;
        }
        public string GetRoleName(int roleId)
        {
            string roleName = "";
            var getRole = _dbContext.UserRoles.Where(x => x.Id == roleId).FirstOrDefault();
            if (getRole != null)
            {
                roleName = getRole.Role;
            }
            return roleName;
        }
		public async Task<List<PlayedSong>> GetTracksDetails(string ApiUrl, string mountPoint, string LogoImage, int numOfTracks)
		{
			string externalApiUrl = $"{ApiUrl}api/OpenAccess/GetRecentlyPlayed?MountPoint={mountPoint}";
			var result = new List<PlayedSong>();

			try
			{
				var response = await _httpClient.GetAsync(externalApiUrl);
				response.EnsureSuccessStatusCode();

				var jsonString = await response.Content.ReadAsStringAsync();
				var tracks = JsonSerializer.Deserialize<List<ApiTrack>>(jsonString, new JsonSerializerOptions
				{
					PropertyNameCaseInsensitive = true
				});
				int a = 1;
				if (tracks != null)
				{
					numOfTracks = tracks.Count > numOfTracks ? numOfTracks : tracks.Count;
					foreach (var trackItem in tracks.Take(numOfTracks))
					{
						if (!string.IsNullOrWhiteSpace(trackItem.track) &&
							(trackItem.track.Contains("~") || trackItem.track.Contains("-")))
						{
							var separator = trackItem.track.Contains("~") ? "~" : "-";
							var parts = trackItem.track.Split(separator, 3, StringSplitOptions.TrimEntries);

							string artist = parts.Length > 0 ? parts[0] : "Unknown Artist";
							string album = parts.Length > 1 ? parts[1] : "Unknown Album";

							string imageUrl = await FetchAlbumArtUrlInternal(artist, album, LogoImage);

							result.Add(new PlayedSong
							{
								Artist = artist,
								Album = album,
								ImageUrl = imageUrl
							});
						}
					}
				}

				return result;
			}
			catch (Exception ex)
			{
				return new List<PlayedSong>();
			}
		}
		public async Task<string> FetchAlbumArtUrlInternal(string artist, string title, string LogoImage)
        {
            try
            {
                string normalizedArtist = NormalizeText(artist);
                string normalizedTitle = NormalizeText(title);
                string searchTerm = $"{normalizedArtist} {normalizedTitle}";
                string itunesUrl = $"https://itunes.apple.com/search?term={UrlEncoder.Default.Encode(searchTerm)}&entity=album&limit=1";

                HttpResponseMessage response = await _httpClient.GetAsync(itunesUrl);
                if (!response.IsSuccessStatusCode)
                    return LogoImage;

                using var stream = await response.Content.ReadAsStreamAsync();
                var json = await JsonDocument.ParseAsync(stream);

                if (json.RootElement.TryGetProperty("results", out JsonElement results) &&
                    results.GetArrayLength() > 0)
                {
                    string imageUrl = results[0].GetProperty("artworkUrl100").GetString();
                    return !string.IsNullOrEmpty(imageUrl)
                        ? imageUrl.Replace("100x100", "600x600")
                        : LogoImage;
                }

                return LogoImage;
            }
            catch
            {
                return LogoImage;
            }
        }
        public async Task<List<RssItem>> GetRssFeedItemsAsync(string rssUrl)
        {
            var rssItems = new List<RssItem>();
            try
            {
                using var httpClient = new HttpClient();
                var xmlContent = await httpClient.GetStringAsync(rssUrl);
                var xdoc = XDocument.Parse(xmlContent);

                var items = xdoc.Descendants("item");

                foreach (var item in items)
                {
                    var title = item.Element("title")?.Value?.Trim();
                    var link = item.Element("link")?.Value?.Trim();
                    var image = item.Element("image")?.Value?.Trim();
                    var pubDate = item.Element("pubDate")?.Value?.Trim();
					string format = "ddd, dd MMM yyyy HH:mm:ss zzz";

					if (DateTimeOffset.TryParseExact(pubDate, format, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTimeOffset date))
					{
						pubDate = date.ToString("dd MMM, yyyy", CultureInfo.InvariantCulture);
					}
					if (!string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(link) && !string.IsNullOrEmpty(image))
                    {
                        rssItems.Add(new RssItem
                        {
                            Title = title??string.Empty,
                            Link = link?? string.Empty,
                            Image = image ?? string.Empty,
                            PubDate = pubDate ?? string.Empty
                        });
                    }
                }
            }
            catch
            {
                rssItems = new List<RssItem>();
            }

            return rssItems;
        }
        public async Task<List<RssItem>> GetCustomRssFeedItemsAsync(Guid rssId,string baseUrl)
        {
            var rssItems = new List<RssItem>();

            try
            {
                var items = await _dbContext.CustomRSSFeed
                    .Where(x => x.RSSFeedId == rssId)
                    .ToListAsync();

                foreach (var item in items)
                {
                    rssItems.Add(new RssItem
                    {
                        Title = item.Title?.Trim() ?? string.Empty,
                        Link = item.Link?.Trim() ?? string.Empty,
                        Image = baseUrl +'/'+item.RssImage?.Trim()?? string.Empty,
                        PubDate = item.PublishedDate.HasValue
                            ? item.PublishedDate.Value.ToString("dd MMM, yyyy", CultureInfo.InvariantCulture)
                            : string.Empty
                    });
                }
            }
            catch (Exception ex)
            {
                // Log exception instead of silently swallowing
                Console.WriteLine($"Error in GetCustomRssFeedItemsAsync: {ex.Message}");
                rssItems = new List<RssItem>();
            }

            return rssItems;
        }

        public async Task<WeatherResult> GetWeatherByZipAsync(string zipcode)
        {
            var today = DateTime.Today;
            var dayName = today.DayOfWeek.ToString();
            var date = today.ToString("MM/dd/yyyy");

            if (string.IsNullOrEmpty(zipcode))
            {
                return new WeatherResult
                {
                    Day = dayName,
                    Date = date,
                    TemperatureF = null,
                    IconUrl = "",
                    Description = "No weather data available"
                };
            }

            string url = $"https://api.openweathermap.org/data/2.5/weather?zip={zipcode},us&units=metric&appid={_apiKey}";

            try
            {
                var response = await _httpClient.GetAsync(url);
                response.EnsureSuccessStatusCode();

                var json = await response.Content.ReadAsStringAsync();
                var data = JObject.Parse(json);

                double tempC = data["main"]["temp"].Value<double>();
                int tempF = (int)Math.Round(9 * (tempC / 5) + 32);
                string description = data["weather"]?[0]?["description"]?.ToString() ?? "N/A";
                string icon = data["weather"]?[0]?["icon"]?.ToString();
                string iconUrl = string.IsNullOrEmpty(icon) ? "" : $"https://openweathermap.org/img/wn/{icon}@2x.png";

                return new WeatherResult
                {
                    Day = dayName,
                    Date = date,
                    TemperatureF = tempF,
                    IconUrl = iconUrl,
                    Description = description
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine("Weather API error: " + ex.Message);

                return new WeatherResult
                {
                    Day = dayName,
                    Date = date,
                    TemperatureF = null,
                    IconUrl = "",
                    Description = "No weather data available"
                };
            }


        }
        private string NormalizeText(string text)
        {
            return text?.Trim().ToLowerInvariant() ?? string.Empty;
        }
		public async Task<MountPointResponse> CreateMountPointAsync(MountPointRequest payload, string url)
		{
			url = url + "/api/create_mountpoint";

			
			var json = System.Text.Json.JsonSerializer.Serialize(payload);
			var content = new StringContent(json, Encoding.UTF8, "application/json");

			try
			{
				var response = await _httpClient.PostAsync(url, content);
				if (!response.IsSuccessStatusCode)
				{
					var errorContent = await response.Content.ReadAsStringAsync();
					var result = System.Text.Json.JsonSerializer.Deserialize<MountPointResponse>(errorContent, new JsonSerializerOptions
					{
						PropertyNameCaseInsensitive = true
					});

					return result;
					// optionally deserialize error response here
				}
				else
				{
					var responseBody = await response.Content.ReadAsStringAsync();

					var result = System.Text.Json.JsonSerializer.Deserialize<MountPointResponse>(responseBody, new JsonSerializerOptions
					{
						PropertyNameCaseInsensitive = true
					});

					return result;
				}
				//response.EnsureSuccessStatusCode();


			}
			catch (HttpRequestException ex)
			{
				Console.WriteLine($"HTTP error: {ex.Message}");
				return new MountPointResponse
				{
					status = "error",
					message = "Request failed"
				};
			}
			catch (Exception ex)
			{
				Console.WriteLine($"HTTP error: {ex.Message}");
				return new MountPointResponse
				{
					status = "error",
					message = "Request failed"
				};
			}
		}
		public async Task<MountPointResponse> DeleteMountPointAsync(string mountPoint, string url)
		{
			url = url + "/api/delete_mountpoint";
			var payload = new { mount = mountPoint };
			var json = JsonSerializer.Serialize(payload);

			
			var content = new StringContent(json, Encoding.UTF8, "application/json");

			try
			{
				var response = await _httpClient.PostAsync(url, content);
				if (!response.IsSuccessStatusCode)
				{
					var errorContent = await response.Content.ReadAsStringAsync();
					var result = System.Text.Json.JsonSerializer.Deserialize<MountPointResponse>(errorContent, new JsonSerializerOptions
					{
						PropertyNameCaseInsensitive = true
					});

					return result;
					// optionally deserialize error response here
				}
				else
				{
					var responseBody = await response.Content.ReadAsStringAsync();

					var result = System.Text.Json.JsonSerializer.Deserialize<MountPointResponse>(responseBody, new JsonSerializerOptions
					{
						PropertyNameCaseInsensitive = true
					});

					return result;
				}
				//response.EnsureSuccessStatusCode();


			}
			catch (HttpRequestException ex)
			{
				Console.WriteLine($"HTTP error: {ex.Message}");
				return new MountPointResponse
				{
					status = "error",
					message = "Request failed"
				};
			}
			catch (Exception ex)
			{
				Console.WriteLine($"HTTP error: {ex.Message}");
				return new MountPointResponse
				{
					status = "error",
					message = "Request failed"
				};
			}
		}
		public async Task<string> GetStreamTitleAsync(string listenerUrl)
		{
		
			try
			{
				var username = "admin";
				var password = "==Audio15525!!==";
				var byteArray = Encoding.ASCII.GetBytes($"{username}:{password}");


				string statusUrl = GetStatsUrl(listenerUrl);
				using (HttpClient client = new HttpClient())
				{
					client.DefaultRequestHeaders.Authorization =
					new AuthenticationHeaderValue("Basic", Convert.ToBase64String(byteArray));

					// Fetch the XML
					string xmlContent = await client.GetStringAsync(statusUrl);

					// Load XML
					XDocument doc = XDocument.Parse(xmlContent);
					
					// Find <source> node with matching <listenurl>
					var source = doc.Descendants("source")
									.FirstOrDefault(x =>
										string.Equals(
			(string)x.Element("listenurl"),
			listenerUrl,
			StringComparison.OrdinalIgnoreCase));

					// Return <title> if exists, otherwise blank
					return source?.Element("title")?.Value ?? string.Empty;
				}
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error: {ex.Message}");
				return string.Empty;
			}
		}
		private static string GetStatsUrl(string listenerUrl)
		{
			try
			{
				var uri = new Uri(listenerUrl);
				string scheme = uri.Scheme;          // http or https
				string host = uri.Host;              // cast.streamkast.co
				int port = uri.Port;                 // 8604, 8535, etc.

				return $"{scheme}://{host}:{port}/admin/stats.xml";
			}
			catch
			{
				return string.Empty;
			}
		}
		public async Task<List<string>> GetVideoUrls(string hostedUrl, string mountPoint, int ChannelId)
		{
			try
			{
				
				string url = $"{hostedUrl}api/VastApi/GetVideoPreRoll?mountPoint={mountPoint}&ChannelId={ChannelId}";
				HttpResponseMessage response = await _httpClient.GetAsync(url);
				if (!response.IsSuccessStatusCode)
					return new List<string>();
				var json = await response.Content.ReadAsStringAsync();
				var data = JObject.Parse(json);
				var entityList = data["Entity"]?.ToObject<List<string>>() ?? new List<string>();
				//using var stream = await response.Content.ReadAsStreamAsync();
				//var json = await JsonDocument.ParseAsync(stream);
				return entityList;
			}
			catch (Exception ex)
			{
				Console.WriteLine($"Error: {ex.Message}");
				return new List<string>(); ;
			}
		}
	}
	}
