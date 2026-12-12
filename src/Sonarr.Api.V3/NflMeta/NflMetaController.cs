using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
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
        private readonly IDiskProvider _disk;
        private readonly IConfigService _config;

        public NflMetaController(ISeriesService seriesService,
                                 IEpisodeService episodeService,
                                 IAddSeriesService addSeriesService,
                                 IRootFolderService rootFolderService,
                                 IQualityProfileService qualityProfileService,
                                 IAppFolderInfo appFolderInfo,
                                 IDiskProvider disk,
                                 IConfigService config)
        {
            _seriesService = seriesService;
            _episodeService = episodeService;
            _addSeriesService = addSeriesService;
            _rootFolderService = rootFolderService;
            _qualityProfileService = qualityProfileService;
            _appFolderInfo = appFolderInfo;
            _disk = disk;
            _config = config;
        }

        [HttpGet("storage")]
        public object Storage()
        {
            var library = NflLibrary.Load(_config);
            var unsafeSeasons = _seriesService.GetAllSeries()
                .Where(s => NflMetaCatalog.IsSeason(s.TvdbId) && !string.IsNullOrWhiteSpace(s.Path) && NflLibrary.InAppData(s.Path, _appFolderInfo.AppDataFolder))
                .Select(s => -s.TvdbId).ToList();

            return new
            {
                Root = library?.Root,
                QualityProfileId = library?.QualityProfileId,
                UnsafeSeasons = unsafeSeasons
            };
        }

        [HttpPost("seasons/sync")]
        public IActionResult SyncSeasons([FromBody] NflLibrarySelection selection = null)
        {
            var confirm = selection != null && (selection.RootFolderId != 0 || selection.QualityProfileId != 0);
            var library = confirm ? new NflLibrary { QualityProfileId = selection.QualityProfileId } : NflLibrary.Load(_config);
            var root = _rootFolderService.All().FirstOrDefault(r => confirm ? r.Id == selection.RootFolderId : library != null && r.Path.PathEquals(library.Root));
            if (root == null || library == null || !_qualityProfileService.All().Any(p => p.Id == library.QualityProfileId))
            {
                return BadRequest(new { Message = "Choose a library and quality profile in Settings → NFLMeta." });
            }

            library.Root = root.Path;
            try
            {
                if (!_disk.FolderExists(root.Path) || NflLibrary.InAppData(root.Path, _appFolderInfo.AppDataFolder))
                {
                    return BadRequest(new { Message = "Choose an available library outside the application data folder." });
                }

                if (!confirm)
                {
                    library.Verify();
                }
                else
                {
                    using var probe = new FileStream(Path.Combine(root.Path, Path.GetRandomFileName()), FileMode.CreateNew, FileAccess.Write, FileShare.None, 1, FileOptions.DeleteOnClose);
                    probe.WriteByte(0);
                    probe.Flush();
                    library.Confirm(_config);
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                return BadRequest(new { Message = "Check the library mount, marker and write permissions before confirming storage." });
            }

            try
            {
                var catalog = NflMetaCatalogSource.Load();
                var added = PopulateSeasons(catalog, library);
                return Ok(new { Added = added.Select(s => s.Year).OrderBy(y => y).ToList(), Available = catalog.Games.Select(g => g.Year).Distinct().OrderBy(y => y).ToList() });
            }
            catch (Exception ex) when (ex is InvalidOperationException || ex is IOException || ex is UnauthorizedAccessException)
            {
                return StatusCode(503, new { Message = "Season sync could not finish. Check your NFLMeta connection and storage, then retry. Existing seasons are kept." });
            }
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
            var apiKey = request?.ApiKey;
            try
            {
                // Validate the full response before replacing a working connection.
                if (string.IsNullOrWhiteSpace(apiKey) && global::System.IO.File.Exists(path))
                {
                    apiKey = global::System.IO.File.ReadAllText(path).Trim();
                }

                catalog = NflMetaCatalogSource.FetchApiKey(apiKey);
                var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
                try
                {
                    _disk.WritePrivateFile(temporary, apiKey.Trim());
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
            catch (NflMetaConnectionException ex)
            {
                return BadRequest(new { Message = ex.Message + " The previous connection was preserved." });
            }
            catch (InvalidDataException)
            {
                return BadRequest(new { Message = "NFLMeta returned an invalid catalogue. Retry later. The previous connection was preserved." });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return BadRequest(new { Message = "Could not read or save the NFLMeta key. Check app data permissions and free space." });
            }
            catch (Exception)
            {
                return BadRequest(new { Message = "Could not verify and save the NFLMeta catalogue. Check your API key and account access. The previous connection was preserved." });
            }

            NflMetaCatalogSource.Remember(apiKey.Trim(), catalog);
            return Ok(new { Message = "NFLMeta key verified and saved. Confirm storage to sync seasons." });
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
                    Example = catalog.Games.First().Filename,
                    GameCount = catalog.Games.Count,
                    SeasonCount = seasons,
                    Message = live ? $"Connected to NFLMeta — {catalog.Games.Count:N0} games across {seasons} seasons. Refreshes every five minutes when used."
                        : $"Offline NFLMeta test catalogue — {catalog.Games.Count:N0} games. Live NFLMeta is not connected."
                };
            }
            catch (Exception)
            {
                // Never serialize the API key or transport exception.
                return new { Connected = false, HasApiKey = global::System.IO.File.Exists(Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE")), Source = "unavailable", LastSuccess = NflMetaCatalogSource.LastSuccess, Message = "NFLMeta is unavailable. Check the key and connection. Season sync will resume when the catalogue is available." };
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

        private List<NzbDrone.Core.Tv.Series> PopulateSeasons(NflMetaCatalog catalog, NflLibrary library)
        {
            var existing = _seriesService.GetAllSeries().Select(series => series.TvdbId).ToHashSet();
            var missing = catalog.Games
                .Select(game => game.Year)
                .Distinct()
                .Where(year => !existing.Contains(-year))
                .Select(year => new NzbDrone.Core.Tv.Series
                {
                    TvdbId = -year,
                    RootFolderPath = library.Root,
                    QualityProfileId = library.QualityProfileId,
                    AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None }
                })
                .ToList();

            return missing.Count == 0 ? new List<NzbDrone.Core.Tv.Series>() : _addSeriesService.AddSeries(missing, true);
        }
    }

    public class NflLibrarySelection
    {
        public int RootFolderId { get; set; }
        public int QualityProfileId { get; set; }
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
