using Azure.Core;
using System.Net.Http;
using System.Text.Encodings.Web;
using System.Text.Json;
using TrueCastMobileAPI.Data;
using TrueCastMobileAPI.Model;
namespace TrueCastMobileAPI.Services
{
    public class FacebookService
    {
        private readonly TruCastContext _dbContext;
        private readonly HttpClient _httpClient;
   
        public FacebookService(TruCastContext dbContext, HttpClient httpClient)
        {
            _dbContext = dbContext;
            _httpClient = httpClient;
        }
        private string ExtractUsernameFromUrl(string facebookUrl)
        {
            var uri = new Uri(facebookUrl);
            return uri.Segments.Last().TrimEnd('/');
        }
        public async Task<string> GetPageIdFromUsernameAsync(string username)
        {
            string _accessToken = "EAAR5PPUCF0MBOyluElJU2qTS0fUkw0Y0uAooXZCu9So82hyBLA8iU3wvGjS0IiIztlWQkowJ5WZCCyZA0WhV9UOsf2Pg2j5a7ml9XuuJrJGt2TQMCOtNbKf3DfZCtS6AbyUYmsIF5t6ivZCZCc48mK4h8qDdmaJ2YsCo3B1WrfizL8WbYUEyuuSI4iitmLhV0zuVnEURmpZBEloNJFILLGZBBuDet2NS939jMUQIPTY0iO7yFM4ZD";
            var url = $"https://graph.facebook.com/v19.0/me?access_token={_accessToken}";
            var response = await _httpClient.GetAsync(url);
            response.EnsureSuccessStatusCode();
            var content = await response.Content.ReadAsStringAsync();
            var data = JsonSerializer.Deserialize<JsonElement>(content);
            return data.GetProperty("id").GetString();
        }
        public async Task<string> GetTop8PostsFromPageUrlAsync(string pageUrl)
        {
            string username = ExtractUsernameFromUrl(pageUrl);
            string pageId = await GetPageIdFromUsernameAsync(username);
            string _accessToken = "EAAR5PPUCF0MBO3rvIQKTXxbzaldO66DZAgvB8Arlt3IAM1tLODowl3lZCHrZBL2tlg0SqRpHJZCOZBg8tveWVZC9MlOGmhERTeZBHayWJ3ZADyDfTPZBrGR0MPTkHWd95iXrFscojZARnapkmvLx8A6C4Qq354lXrku6fX5THZB8T4rmlpyNJtXcMgRbZC9ZCcp9CAQB4yqFWnEZCdaHXMsKtyS0gJR9tfd0DY5Ao3HZAUy";
            string feedUrl = $"https://graph.facebook.com/v19.0/{pageId}/feed?access_token={_accessToken}&limit=8";

            var response = await _httpClient.GetAsync(feedUrl);
            response.EnsureSuccessStatusCode();

            return await response.Content.ReadAsStringAsync();
        }

    }
}
