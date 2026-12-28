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

        [HttpGet("mounts")]
        public object Mounts()
        {
            return NflContainerMounts.Read(_appFolderInfo.AppDataFolder).Select(m => new
            {
                m.Path,
                m.ReadOnly,
                FreeSpace = _disk.GetAvailableSpace(m.Path)
            }).ToList();
        }

        [HttpGet("library/check")]
        public object CheckLibrary([FromQuery] string path)
        {
            // The mount check only means something inside a container.
            var inContainer = global::System.IO.File.Exists("/.dockerenv") || global::System.IO.File.Exists("/run/.containerenv");
            return NflLibraryScan.Scan(path, inContainer ? NflContainerMounts.Read(_appFolderInfo.AppDataFolder) : null);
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

        [HttpPost("setup-diagnostics")]
        public IActionResult StartDiagnostics([FromBody] NflSetupConsent request)
        {
            if (request?.ShareSetupDiagnostics == true)
            {
                _ = NflSetupDiagnostics.Report(_appFolderInfo.AppDataFolder, "started");
            }

            return Ok(new { Accepted = request?.ShareSetupDiagnostics == true });
        }

        [HttpPost("connection")]
        public IActionResult Connect([FromBody] NflMetaConnection request)
        {
            void Report(string milestone)
            {
                if (request?.ShareSetupDiagnostics == true)
                {
                    _ = NflSetupDiagnostics.Report(_appFolderInfo.AppDataFolder, milestone);
                }
            }

            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_API_KEY_FILE");
            if (string.IsNullOrWhiteSpace(path))
            {
                Report("storage_failed");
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
                Report("connection_failed");
                return BadRequest(new { Message = ex.Message + " The previous connection was preserved." });
            }
            catch (InvalidDataException)
            {
                Report("connection_failed");
                return BadRequest(new { Message = "NFLMeta returned an invalid catalogue. Retry later. The previous connection was preserved." });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                Report("storage_failed");
                return BadRequest(new { Message = "Could not read or save the NFLMeta key. Check app data permissions and free space." });
            }
            catch (Exception)
            {
                Report("connection_failed");
                return BadRequest(new { Message = "Could not verify and save the NFLMeta catalogue. Check your API key and account access. The previous connection was preserved." });
            }

            NflMetaCatalogSource.Remember(apiKey.Trim(), catalog);
            Report("connected");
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

        private List<NzbDrone.Core.Tv.Series> PopulateSeasons(NflMetaCatalog catalog, NflLibrary library)
        {
            var existing = _seriesService.GetAllSeries().Select(series => series.TvdbId).ToHashSet();
            var missing = catalog.Games
                .Select(game => game.Year)
                .Distinct()
                .Where(year => !existing.Contains(-year))
                .Select(year => NflSeasonDiscovery.NewSeason(year, library))
                .ToList();

            return missing.Count == 0 ? new List<NzbDrone.Core.Tv.Series>() : _addSeriesService.AddSeries(missing, true);
        }
    }

    public class NflLibrarySelection
    {
        public int RootFolderId { get; set; }
        public int QualityProfileId { get; set; }
    }

    public class NflSetupConsent
    {
        public bool ShareSetupDiagnostics { get; set; }
    }

    public class NflMetaConnection : NflSetupConsent
    {
        public string ApiKey { get; set; }
    }
}
