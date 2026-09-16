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
            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_PROVIDER_URL_FILE");
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest(new { Message = "Live connection storage is not configured on this instance." });
            }

            try
            {
                // Validate the full response before replacing a working connection.
                NflMetaCatalogSource.Fetch(request?.ProviderUrl);
                var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    global::System.IO.File.WriteAllText(temporary, request.ProviderUrl.Trim());
                    global::System.IO.File.Move(temporary, path, true);
                }
                finally
                {
                    if (global::System.IO.File.Exists(temporary))
                    {
                        global::System.IO.File.Delete(temporary);
                    }
                }

                return Ok(new { Message = "NFLMeta connection verified and saved." });
            }
            catch (Exception)
            {
                return BadRequest(new { Message = "Could not verify and save the NFLMeta catalogue. Check your existing provider URL and access. The previous connection was preserved." });
            }
        }

        [HttpGet("status")]
        public object Status()
        {
            try
            {
                var catalog = NflMetaCatalogSource.Load();
                var live = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_PROVIDER_URL_FILE"));
                var seasons = catalog.Games.Select(g => g.Year).Distinct().Count();
                return new
                {
                    Connected = live,
                    Source = live ? "live" : "offline",
                    GameCount = catalog.Games.Count,
                    SeasonCount = seasons,
                    Message = live ? $"Connected to NFLMeta — {catalog.Games.Count:N0} games across {seasons} seasons. Refreshes every five minutes when used."
                        : $"Offline NFLMeta test catalogue — {catalog.Games.Count:N0} games. Live NFLMeta is not connected."
                };
            }
            catch (Exception)
            {
                // Never serialize the token-bearing URL or transport exception.
                return new { Connected = false, Source = "unavailable", Message = "NFLMeta is not connected. Check the private provider URL and provider access. TVDB search is disabled." };
            }
        }
    }

    public class NflMetaConnection
    {
        public string ProviderUrl { get; set; }
    }
}
