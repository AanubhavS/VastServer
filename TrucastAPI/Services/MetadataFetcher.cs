using HtmlAgilityPack;
using TrueCastMobileAPI.Model;

namespace TrueCastMobileAPI.Services
{
    public class MetadataFetcher
    {
        //public async Task<Metadata> FetchMetadataAsync(string url)
        //{
        //    var web = new HtmlWeb();
        //    var document = await web.LoadFromWebAsync(url);

        //    var title = document.DocumentNode.SelectSingleNode("//title")?.InnerText ?? "No Title";
        //    var description = document.DocumentNode.SelectSingleNode("//meta[@name='description']")?.GetAttributeValue("content", "No Description");
        //    var keywords = document.DocumentNode.SelectSingleNode("//meta[@name='keywords']")?.GetAttributeValue("content", "No Keywords");

        //    return new Metadata
        //    {
        //        Url = url,
        //        Title = title,
        //        Description = description,
        //        Keywords = keywords,
        //        FetchedAt = DateTime.Now,
        //        IsActive = true
        //    };
        //}

        public async Task<Metadata> FetchMetadataWithStreamAsync(string url)
        {
            using var httpClient = new HttpClient
            {
                Timeout = TimeSpan.FromSeconds(5)
            };

            var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Add("Icy-MetaData", "1"); // Request ICY metadata
            var response = await httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);

            var icyHeaders = response.Headers
                .ToDictionary(h => h.Key, h => string.Join(", ", h.Value));

            Metadata metadata = new Metadata
            {
                Url = url,
                Title = icyHeaders.ContainsKey("icy-name") ? icyHeaders["icy-name"] : "No Title",
                Description = icyHeaders.ContainsKey("icy-description") ? icyHeaders["icy-description"] : "No Description",
                FetchedAt = DateTime.Now
            };

            if (response.Content.Headers.ContentType?.MediaType == "audio/mpeg" &&
                icyHeaders.ContainsKey("icy-metaint"))
            {
                int metaInt = int.Parse(icyHeaders["icy-metaint"]);
                await using var stream = await response.Content.ReadAsStreamAsync();
                metadata.Title = await ExtractIcyStreamTitleAsync(stream, metaInt) ?? metadata.Title;
            }

            // Split the Title into Artist and Track if possible
            if (!string.IsNullOrEmpty(metadata.Title) && metadata.Title.Contains(" - "))
            {
                var parts = metadata.Title.Split(" - ", 2); // Split into two parts: Artist and Track
                metadata.Artist = parts[0].Trim();
                metadata.Title = parts[1].Trim(); // Update Title to hold the Track name
            }
            else
            {
                metadata.Artist = "Unknown Artist"; // Default if no '-' is present
            }

            return metadata;
        }


        private async Task<string?> ExtractIcyStreamTitleAsync(Stream stream, int metaInt)
        {
            byte[] buffer = new byte[metaInt];
            byte[] metaBuffer = new byte[4080];

            while (true)
            {
                // Read stream data
                await stream.ReadAsync(buffer, 0, metaInt);
                int metaLength = stream.ReadByte() * 16; // Length of metadata in bytes

                if (metaLength > 0)
                {
                    await stream.ReadAsync(metaBuffer, 0, metaLength);
                    string metadata = System.Text.Encoding.UTF8.GetString(metaBuffer, 0, metaLength);

                    // Parse for 'StreamTitle'
                    var match = System.Text.RegularExpressions.Regex.Match(metadata, "StreamTitle='(.*?)';");
                    if (match.Success)
                        return match.Groups[1].Value;
                }
            }
        }

    }
}
