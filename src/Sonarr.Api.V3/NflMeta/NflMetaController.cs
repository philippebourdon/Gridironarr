using System;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Core.MetadataSource.NflMeta;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    [V3ApiController("nflmeta")]
    public class NflMetaController : Controller
    {
        [HttpPost("connection")]
        public IActionResult Connect([FromBody] NflMetaConnection request)
        {
            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest(new { Message = "Live connection storage is not configured on this instance." });
            }

            try
            {
                // Validate the full response before replacing a working connection.
                var apiKey = request?.ApiKey;
                if (string.IsNullOrWhiteSpace(apiKey) && global::System.IO.File.Exists(path))
                {
                    apiKey = global::System.IO.File.ReadAllText(path).Trim();
                }

                NflMetaCatalogSource.FetchApiKey(apiKey);
                var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    global::System.IO.File.WriteAllText(temporary, apiKey.Trim());
                    global::System.IO.File.Move(temporary, path, true);
                }
                finally
                {
                    if (global::System.IO.File.Exists(temporary))
                    {
                        global::System.IO.File.Delete(temporary);
                    }
                }

                return Ok(new { Message = "NFLMeta API key verified and saved." });
            }
            catch (Exception)
            {
                return BadRequest(new { Message = "Could not verify and save the NFLMeta catalogue. Check your API key and account access. The previous connection was preserved." });
            }
        }

        [HttpGet("status")]
        public object Status()
        {
            try
            {
                var catalog = NflMetaCatalogSource.Load();
                var live = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE"));
                var seasons = catalog.Games.Select(g => g.Year).Distinct().Count();
                return new
                {
                    Connected = live,
                    HasApiKey = live,
                    Source = live ? "live" : "offline",
                    GameCount = catalog.Games.Count,
                    SeasonCount = seasons,
                    Message = live ? $"Connected to NFLMeta — {catalog.Games.Count:N0} games across {seasons} seasons. Refreshes every five minutes when used."
                        : $"Offline NFLMeta test catalogue — {catalog.Games.Count:N0} games. Live NFLMeta is not connected."
                };
            }
            catch (Exception)
            {
                // Never serialize the API key or transport exception.
                return new { Connected = false, HasApiKey = global::System.IO.File.Exists(Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE")), Source = "unavailable", Message = "NFLMeta is not connected. Enter or test your API key in Settings → NFLMeta." };
            }
        }
    }

    public class NflMetaConnection
    {
        public string ApiKey { get; set; }
    }
}
