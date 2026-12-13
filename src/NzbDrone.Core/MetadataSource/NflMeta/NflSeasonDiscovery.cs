using System;
using System.Linq;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;
using NzbDrone.Core.Messaging.Commands;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.RootFolders;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class DiscoverNflSeasonCommand : Command
    {
        public override bool IsLongRunning => true;
    }

    public class NflSeasonDiscovery : IExecute<DiscoverNflSeasonCommand>
    {
        private readonly ISeriesService _series;
        private readonly IAddSeriesService _add;
        private readonly IRootFolderService _roots;
        private readonly IQualityProfileService _profiles;
        private readonly IConfigService _config;
        private readonly IAppFolderInfo _folders;

        public NflSeasonDiscovery(ISeriesService series,
                                  IAddSeriesService add,
                                  IRootFolderService roots,
                                  IQualityProfileService profiles,
                                  IConfigService config,
                                  IAppFolderInfo folders)
        {
            _series = series;
            _add = add;
            _roots = roots;
            _profiles = profiles;
            _config = config;
            _folders = folders;
        }

        internal static bool InSeason(DateTime now) => now.Month >= 8 || now.Month <= 2;

        // January and February playoffs belong to the prior calendar year's season.
        internal static int SeasonYear(DateTime now) => now.Month <= 2 ? now.Year - 1 : now.Year;

        public static Series NewSeason(int year, NflLibrary library) => new Series
        {
            TvdbId = -year,
            RootFolderPath = library.Root,
            QualityProfileId = library.QualityProfileId,
            Monitored = false,
            MonitorNewItems = NewItemMonitorTypes.None,
            AddOptions = new AddSeriesOptions { Monitor = MonitorTypes.None }
        };

        public void Execute(DiscoverNflSeasonCommand message)
        {
            Discover(DateTime.UtcNow, message.Trigger == CommandTrigger.Manual, Published);
        }

        internal void Discover(DateTime now, bool manual, Func<int, bool> published)
        {
            if (!manual && now.Month is 3 or 4)
            {
                return;
            }

            var year = SeasonYear(now);
            if (_series.AllSeriesTvdbIds().Contains(-year))
            {
                return;
            }

            var library = NflLibrary.Load(_config);
            if (library == null)
            {
                return;
            }

            if (!_roots.All().Any(r => r.Path.PathEquals(library.Root)) ||
                !_profiles.All().Any(p => p.Id == library.QualityProfileId) ||
                NflLibrary.InAppData(library.Root, _folders.AppDataFolder))
            {
                throw new InvalidOperationException("Confirm NFL storage and quality profile before season discovery.");
            }

            library.Verify();
            if (published(year) && !_series.AllSeriesTvdbIds().Contains(-year))
            {
                library.Verify();
                _add.AddSeries(NewSeason(year, library));
            }
        }

        private static bool Published(int year)
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE")) &&
                string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("GRIDIRONARR_TEST_CATALOG_ENDPOINT")))
            {
                // Request one game before fetching the larger catalogue with canonical Plex slots.
                var key = NflScheduleClient.ReadKey();
                if (key == null)
                {
                    return false;
                }

                var page = NflScheduleClient.Read(key, $"games?season={year}&limit=1");
                if ((int?)page["data"]?.First?["seasonYear"] != year)
                {
                    return false;
                }
            }

            return NflMetaCatalogSource.Load().Games.Any(g => g.Year == year);
        }
    }
}
