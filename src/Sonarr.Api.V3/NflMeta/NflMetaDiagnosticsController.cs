using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Datastore;
using NzbDrone.Core.Download;
using NzbDrone.Core.HealthCheck;
using NzbDrone.Core.Indexers;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    [V3ApiController("nflmeta/diagnostics")]
    public class NflMetaDiagnosticsController : Controller
    {
        private readonly IConfigService _config;
        private readonly IRootFolderService _roots;
        private readonly IQualityProfileService _profiles;
        private readonly IIndexerFactory _indexers;
        private readonly IDownloadClientFactory _clients;
        private readonly IMainDatabase _database;
        private readonly IHealthCheckService _health;
        private readonly IOsInfo _os;

        public NflMetaDiagnosticsController(IConfigService config,
                                            IRootFolderService roots,
                                            IQualityProfileService profiles,
                                            IIndexerFactory indexers,
                                            IDownloadClientFactory clients,
                                            IMainDatabase database,
                                            IHealthCheckService health,
                                            IOsInfo os)
        {
            _config = config;
            _roots = roots;
            _profiles = profiles;
            _indexers = indexers;
            _clients = clients;
            _database = database;
            _health = health;
            _os = os;
        }

        [HttpGet]
        [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
        public object GetDiagnostics()
        {
            // Only explicit scalar fields. Never include raw configuration, log text or provider results.
            var indexers = _indexers.All();
            var checks = _health.Results();
            var revision = Environment.GetEnvironmentVariable("GRIDIRONARR_REVISION") ?? string.Empty;
            return new
            {
                SchemaVersion = 1,
                Version = BuildInfo.Version.ToString(),
                Revision = Regex.IsMatch(revision, @"\A[0-9a-f]{40}\z") ? revision : null,
                Platform = _os.IsDocker ? "docker" : OsInfo.IsWindows ? "windows" : OsInfo.IsOsx ? "macos" : OsInfo.IsLinux ? "linux" : "other",
                Database = _database.DatabaseType,
                Storage = GetStorageState(),
                LastCatalogRefresh = NflMetaCatalogSource.LastSuccess,
                InteractiveIndexers = indexers.Count(i => i.EnableInteractiveSearch),
                AutomaticIndexers = indexers.Count(i => i.EnableAutomaticSearch),
                RssIndexers = indexers.Count(i => i.EnableRss),
                DownloadClients = _clients.All().Count(c => c.Enable),
                CompletedHandling = _config.EnableCompletedDownloadHandling,
                Warnings = checks.Count(c => c.Type == HealthCheckResult.Warning),
                Errors = checks.Count(c => c.Type == HealthCheckResult.Error)
            };
        }

        private string GetStorageState()
        {
            try
            {
                var library = NflLibrary.Load(_config);
                if (library == null)
                {
                    return "unconfigured";
                }

                if (!_roots.All().Any(r => r.Path == library.Root) || !_profiles.All().Any(p => p.Id == library.QualityProfileId))
                {
                    return "selectionMissing";
                }

                library.Verify();
                return "verified";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
            {
                return "unavailable";
            }
        }
    }
}
