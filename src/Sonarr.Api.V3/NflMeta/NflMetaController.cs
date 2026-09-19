using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NLog;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    [V3ApiController("nflmeta")]
    public class NflMetaController : Controller
    {
        private readonly ISeriesService _seriesService;
        private readonly IEpisodeService _episodeService;
        private readonly IAddSeriesService _addSeriesService;
        private readonly IRootFolderService _rootFolderService;
        private readonly IQualityProfileService _qualityProfileService;
        private readonly IAppFolderInfo _appFolderInfo;
        private readonly Logger _logger;

        public NflMetaController(ISeriesService seriesService,
                                 IEpisodeService episodeService,
                                 IAddSeriesService addSeriesService,
                                 IRootFolderService rootFolderService,
                                 IQualityProfileService qualityProfileService,
                                 IAppFolderInfo appFolderInfo,
                                 Logger logger)
        {
            _seriesService = seriesService;
            _episodeService = episodeService;
            _addSeriesService = addSeriesService;
            _rootFolderService = rootFolderService;
            _qualityProfileService = qualityProfileService;
            _appFolderInfo = appFolderInfo;
            _logger = logger;
        }

        [HttpPost("seasons/sync")]
        public IActionResult SyncSeasons()
        {
            var catalog = NflMetaCatalogSource.Load();
            var added = PopulateSeasons(catalog);
            return Ok(new { Added = added.Select(s => s.Year).OrderBy(y => y).ToList(), Available = catalog.Games.Select(g => g.Year).Distinct().OrderBy(y => y).ToList() });
        }

        [HttpPost("connection")]
        public IActionResult Connect([FromBody] NflMetaConnection request)
        {
            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (string.IsNullOrWhiteSpace(path))
            {
                return BadRequest(new { Message = "Live connection storage is not configured on this instance." });
            }

            NflMetaCatalog catalog;
            try
            {
                // Validate the full response before replacing a working connection.
                var apiKey = request?.ApiKey;
                if (string.IsNullOrWhiteSpace(apiKey) && global::System.IO.File.Exists(path))
                {
                    apiKey = global::System.IO.File.ReadAllText(path).Trim();
                }

                catalog = NflMetaCatalogSource.FetchApiKey(apiKey);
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
            }
            catch (Exception)
            {
                return BadRequest(new { Message = "Could not verify and save the NFLMeta catalogue. Check your API key and account access. The previous connection was preserved." });
            }

            try
            {
                var added = PopulateSeasons(catalog);
                var available = catalog.Games.Select(game => game.Year).Distinct().Count();
                return Ok(new { Message = $"NFLMeta API key verified and saved. {available} seasons are available; {added.Count} were added to the library." });
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "NFLMeta connected, but the season catalogue could not be populated");
                return StatusCode(500, new { Message = "NFLMeta connected, but the season catalogue could not be populated. Retry Test and Save." });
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

        [HttpPost("series/{seriesId}/follow-team")]
        public IActionResult FollowTeam(int seriesId, [FromBody] NflMetaTeamFollow request)
        {
            var series = _seriesService.GetSeries(seriesId);
            if (series == null || !NflMetaCatalog.IsSeason(series.TvdbId))
            {
                return BadRequest(new { Message = "Team following is available for NFL seasons only." });
            }

            var teams = request?.Teams?.Where(t => !string.IsNullOrWhiteSpace(t)).Select(t => t.Trim()).Distinct(StringComparer.OrdinalIgnoreCase).ToList() ?? new List<string>();
            if (!string.IsNullOrWhiteSpace(request?.Team))
            {
                teams.Add(request.Team.Trim());
            }

            var episodes = _episodeService.GetEpisodeBySeries(seriesId);
            var selected = episodes.Where(e => teams.Any(team => IsTeamGame(e.Title, team))).ToList();
            if (teams.Count > 0 && selected.Count == 0)
            {
                return BadRequest(new { Message = "No games for the selected teams were found in this season." });
            }

            _episodeService.SetMonitored(episodes.Select(e => e.Id), false);
            _episodeService.SetMonitored(selected.Select(e => e.Id), true);
            series.Monitored = teams.Count > 0;
            _seriesService.UpdateSeries(series, false);

            return Ok(new { Teams = teams, MonitoredGames = selected.Count });
        }

        [HttpGet("series/{seriesId}/follow-team")]
        public IActionResult FollowTeamStatus(int seriesId)
        {
            var series = _seriesService.GetSeries(seriesId);
            if (series == null || !NflMetaCatalog.IsSeason(series.TvdbId))
            {
                return BadRequest(new { Message = "Team following is available for NFL seasons only." });
            }

            var episodes = _episodeService.GetEpisodeBySeries(seriesId);
            var availableTeams = episodes
                .SelectMany(e => (e.Title ?? string.Empty).Split(new[] { " at " }, StringSplitOptions.None))
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var teams = episodes.Where(e => e.Monitored)
                .SelectMany(e => (e.Title ?? string.Empty).Split(new[] { " at " }, StringSplitOptions.None))
                .Select(part => part.Trim())
                .Where(part => !string.IsNullOrWhiteSpace(part))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            var games = episodes.Where(e => e.Monitored).Select(e => new
            {
                e.Id,
                Week = e.SeasonNumber,
                e.EpisodeNumber,
                e.Title,
                e.AirDate
            }).ToList();

            return Ok(new { Teams = teams, AvailableTeams = availableTeams, MonitoredGames = games.Count, TotalGames = episodes.Count, Games = games });
        }

        private static bool IsTeamGame(string title, string team)
        {
            var parts = (title ?? string.Empty).Split(new[] { " at " }, StringSplitOptions.None);
            return parts.Length == 2 && parts.Any(part => string.Equals(part.Trim(), team, StringComparison.OrdinalIgnoreCase) ||
                                                           part.Trim().EndsWith(" " + team, StringComparison.OrdinalIgnoreCase));
        }

        private List<NzbDrone.Core.Tv.Series> PopulateSeasons(NflMetaCatalog catalog)
        {
            var existingSeries = _seriesService.GetAllSeries();
            var existing = existingSeries.Select(series => series.TvdbId).ToHashSet();
            var root = existingSeries.FirstOrDefault(series => NflMetaCatalog.IsSeason(series.TvdbId))?.RootFolderPath;

            if (string.IsNullOrWhiteSpace(root))
            {
                root = _rootFolderService.All().FirstOrDefault()?.Path;
            }

            if (string.IsNullOrWhiteSpace(root))
            {
                root = Path.Combine(_appFolderInfo.AppDataFolder, "library");
                Directory.CreateDirectory(root);
                _rootFolderService.Add(new RootFolder { Path = root });
            }

            var qualityProfileId = _qualityProfileService.All().OrderBy(profile => profile.Id).Select(profile => profile.Id).FirstOrDefault();
            var missing = catalog.Games
                .Select(game => game.Year)
                .Distinct()
                .Where(year => !existing.Contains(-year))
                .Select(year => new NzbDrone.Core.Tv.Series
                {
                    TvdbId = -year,
                    RootFolderPath = root,
                    QualityProfileId = qualityProfileId,
                    AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None }
                })
                .ToList();

            return missing.Count == 0 ? new List<NzbDrone.Core.Tv.Series>() : _addSeriesService.AddSeries(missing, true);
        }
    }

    public class NflMetaConnection
    {
        public string ApiKey { get; set; }
    }

    public class NflMetaTeamFollow
    {
        public string Team { get; set; }
        public List<string> Teams { get; set; }
    }
}
