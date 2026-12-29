using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Text.RegularExpressions;
using FluentValidation.Results;
using NLog;
using NzbDrone.Common.Cache;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Localization;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Notifications.Plex.Server
{
    public interface IPlexServerService
    {
        void UpdateLibrary(Series series, PlexServerSettings settings);
        void UpdateLibrary(IEnumerable<Series> series, PlexServerSettings settings);
        ValidationFailure Test(PlexServerSettings settings);
        int NflSection(PlexServerSettings settings);
        bool RefreshNflGame(PlexServerSettings settings, int section, string game);
        PlexNflLibraryCheck CheckNflLibrary(PlexServerSettings settings);
    }

    public class PlexNflLibraryCheck
    {
        public string LibraryRoot { get; set; }
        public string MappedRoot { get; set; }
        public string MatchedTitle { get; set; }
        public List<PlexNflLibraryOption> Libraries { get; set; } = new List<PlexNflLibraryOption>();
        public PlexNflLibraryOption Suggestion { get; set; }
    }

    public class PlexNflLibraryOption
    {
        public string Title { get; set; }
        public string Path { get; set; }
        public bool NflAgent { get; set; }
    }

    public class PlexServerService : IPlexServerService
    {
        private readonly ICached<Version> _versionCache;
        private readonly IPlexServerProxy _plexServerProxy;
        private readonly IRootFolderService _rootFolderService;
        private readonly ILocalizationService _localizationService;
        private readonly IConfigService _configService;
        private readonly Logger _logger;

        public PlexServerService(ICacheManager cacheManager, IPlexServerProxy plexServerProxy, IRootFolderService rootFolderService, ILocalizationService localizationService, IConfigService configService, Logger logger)
        {
            _configService = configService;
            _versionCache = cacheManager.GetCache<Version>(GetType(), "versionCache");
            _plexServerProxy = plexServerProxy;
            _rootFolderService = rootFolderService;
            _localizationService = localizationService;
            _logger = logger;
        }

        public void UpdateLibrary(Series series, PlexServerSettings settings)
        {
            UpdateLibrary(new[] { series }, settings);
        }

        public void UpdateLibrary(IEnumerable<Series> multipleSeries, PlexServerSettings settings)
        {
            try
            {
                _logger.Debug("Sending Update Request to Plex Server");
                var watch = Stopwatch.StartNew();

                var version = _versionCache.Get(settings.Host, () => GetVersion(settings), TimeSpan.FromHours(2));
                ValidateVersion(version);

                var sections = GetSections(settings);

                foreach (var series in multipleSeries)
                {
                    UpdateSections(series, sections, settings);
                }

                _logger.Debug("Finished sending Update Request to Plex Server (took {0} ms)", watch.ElapsedMilliseconds);
            }
            catch (Exception ex)
            {
                _logger.Warn(ex, "Failed to Update Plex host: " + settings.Host);
                throw;
            }
        }

        private List<PlexSection> GetSections(PlexServerSettings settings)
        {
            _logger.Debug("Getting sections from Plex host: {0}", settings.Host);

            return _plexServerProxy.GetTvSections(settings).ToList();
        }

        private void ValidateVersion(Version version)
        {
            if (version >= new Version(1, 3, 0) && version < new Version(1, 3, 1))
            {
                throw new PlexVersionException("Found version {0}, upgrade to PMS 1.3.1 to fix library updating and then restart Sonarr", version);
            }
        }

        private Version GetVersion(PlexServerSettings settings)
        {
            _logger.Debug("Getting version from Plex host: {0}", settings.Host);

            var rawVersion = _plexServerProxy.Version(settings);
            var version = new Version(Regex.Match(rawVersion, @"^(\d+[.-]){4}").Value.Trim('.', '-'));

            return version;
        }

        private void UpdateSections(Series series, List<PlexSection> sections, PlexServerSettings settings)
        {
            var rootFolderPath = _rootFolderService.GetBestRootFolderPath(series.Path);
            var seriesRelativePath = rootFolderPath.GetRelativePath(series.Path);

            // Try to update a matching section location before falling back to updating all section locations.
            foreach (var section in sections)
            {
                foreach (var location in section.Locations)
                {
                    var mappedPath = MapRoot(rootFolderPath, settings);

                    if (location.Path.PathEquals(mappedPath.FullPath))
                    {
                        _logger.Debug("Updating matching section location, {0}", location.Path);
                        UpdateSectionPath(seriesRelativePath, section, location, settings);

                        return;
                    }
                }
            }

            if (MetadataSource.NflMeta.NflMetaCatalog.IsSeason(series.TvdbId))
            {
                throw new PlexException("No matching NFL library in Plex. Check the mapped library root.");
            }

            _logger.Debug("Unable to find matching section location, updating all TV sections");

            foreach (var section in sections)
            {
                foreach (var location in section.Locations)
                {
                    UpdateSectionPath(seriesRelativePath, section, location, settings);
                }
            }
        }

        private void UpdateSectionPath(string seriesRelativePath, PlexSection section, PlexSectionLocation location, PlexServerSettings settings)
        {
            var separator = location.Path.Contains('\\') ? "\\" : "/";
            var locationRelativePath = seriesRelativePath.Replace("\\", separator).Replace("/", separator);

            // Plex location paths trim trailing extraneous separator characters, so it doesn't need to be trimmed
            var pathToUpdate = $"{location.Path}{separator}{locationRelativePath}";

            _logger.Debug("Updating section location, {0}", location.Path);
            _plexServerProxy.Update(section.Id, pathToUpdate, settings);
        }

        private static OsPath MapRoot(string rootFolderPath, PlexServerSettings settings)
        {
            var rootFolder = new OsPath(rootFolderPath);

            return settings.MapTo.IsNotNullOrWhiteSpace() && settings.MapFrom.IsNotNullOrWhiteSpace()
                ? new OsPath(settings.MapTo) + (rootFolder - new OsPath(settings.MapFrom))
                : rootFolder;
        }

        // Which Plex TV library holds the NFL library root, as Plex sees it? In
        // Docker the two apps usually mount the same folder at different paths.
        public int NflSection(PlexServerSettings settings)
        {
            var mapped = MapRoot(NflLibrary.Load(_configService).Root, settings).FullPath;
            var matches = GetSections(settings).Where(s => s.Locations.Any(l => l.Path.PathEquals(mapped))).ToList();
            return matches.Count == 1 ? matches[0].Id : 0;
        }

        public bool RefreshNflGame(PlexServerSettings settings, int section, string game)
        {
            return _plexServerProxy.RefreshNflGame(settings, section, game);
        }

        public PlexNflLibraryCheck CheckNflLibrary(PlexServerSettings settings)
        {
            var root = NflLibrary.Load(_configService)?.Root;
            var result = new PlexNflLibraryCheck { LibraryRoot = root };
            var sections = GetSections(settings);

            result.Libraries = sections.SelectMany(s => s.Locations.Select(l => new PlexNflLibraryOption
            {
                Title = s.Title,
                Path = l.Path,
                NflAgent = (s.Agent ?? string.Empty).IndexOf("nflmeta", StringComparison.OrdinalIgnoreCase) >= 0
            })).ToList();

            if (root.IsNullOrWhiteSpace())
            {
                return result;
            }

            var mapped = MapRoot(root, settings).FullPath;
            result.MappedRoot = mapped;
            result.MatchedTitle = result.Libraries.FirstOrDefault(l => l.Path.PathEquals(mapped))?.Title;

            if (result.MatchedTitle == null)
            {
                var nfl = result.Libraries.Where(l => l.NflAgent).ToList();
                if (nfl.Count != 1)
                {
                    nfl = result.Libraries.Where(l => (l.Title ?? string.Empty).IndexOf("NFL", StringComparison.OrdinalIgnoreCase) >= 0).ToList();
                }

                result.Suggestion = nfl.Count == 1 ? nfl[0] : null;
            }

            return result;
        }

        public ValidationFailure Test(PlexServerSettings settings)
        {
            try
            {
                _versionCache.Remove(settings.Host);
                var sections = GetSections(settings);

                if (sections.Empty())
                {
                    return new ValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsPlexValidationNoTvLibraryFound"));
                }

                var nfl = CheckNflLibrary(settings);
                if (nfl.LibraryRoot.IsNotNullOrWhiteSpace() && nfl.MatchedTitle == null)
                {
                    var hint = nfl.Suggestion != null
                        ? $"Set Map From to {nfl.LibraryRoot} and Map To to {nfl.Suggestion.Path} (Plex library \"{nfl.Suggestion.Title}\")."
                        : $"Set Map From to {nfl.LibraryRoot} and Map To to the folder your Plex NFL library uses.";

                    return new NzbDroneValidationFailure("MapTo", $"No Plex TV library uses {nfl.MappedRoot}, so Plex will not refresh after imports. {hint}")
                    {
                        IsWarning = true
                    };
                }
            }
            catch (PlexAuthenticationException ex)
            {
                _logger.Error(ex, "Unable to connect to Plex Media Server");
                return new ValidationFailure("AuthToken", _localizationService.GetLocalizedString("NotificationsValidationInvalidAuthenticationToken"));
            }
            catch (PlexException ex)
            {
                return new NzbDroneValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToConnect", new Dictionary<string, object> { { "exceptionMessage", ex.Message } }));
            }
            catch (Exception ex)
            {
                _logger.Error(ex, "Unable to connect to Plex Media Server");

                return new NzbDroneValidationFailure("Host", _localizationService.GetLocalizedString("NotificationsValidationUnableToConnectToService", new Dictionary<string, object> { { "serviceName", "Plex Media Server" } }))
                       {
                           DetailedDescription = ex.Message
                       };
            }

            return null;
        }
    }
}
