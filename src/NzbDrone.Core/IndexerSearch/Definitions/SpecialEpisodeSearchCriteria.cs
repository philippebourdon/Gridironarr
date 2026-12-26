using NzbDrone.Core.MetadataSource.NflMeta.Monitoring;

namespace NzbDrone.Core.IndexerSearch.Definitions
{
    public class SpecialEpisodeSearchCriteria : SearchCriteriaBase
    {
        public bool NflSingleGame { get; set; }
        public bool NflBacklog { get; set; }
        public bool RecentNflGame { get; set; }
        public string[] EpisodeQueryTitles { get; set; }

        public override string ToString()
        {
            // NFL games and weeks use this criteria; name the game or week, not "Specials".
            if (Episodes != null && Episodes.Count == 1)
            {
                return string.Format("[{0}] {1}", Series.Title, Episodes[0].Title);
            }

            if (Episodes != null && Episodes.Count > 1)
            {
                return string.Format("[{0}] {1} ({2} games)", Series.Title, NflMonitoringService.NflWeekName(Episodes[0].SeasonNumber), Episodes.Count);
            }

            return string.Format("[{0} : {1}]", Series.Title, string.Join(",", EpisodeQueryTitles ?? new string[0]));
        }
    }
}
