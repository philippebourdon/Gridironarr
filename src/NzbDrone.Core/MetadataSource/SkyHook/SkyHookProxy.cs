using System;
using System.Collections.Generic;
using NzbDrone.Core.Exceptions;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.SkyHook
{
    // Gridironarr: NFLMeta is the only metadata source. The class keeps its
    // upstream name so Sonarr's DI wiring and interfaces stay intact, but it
    // never contacts SkyHook/TheTVDB. Non-NFL ids are reported as not found.
    public class SkyHookProxy : IProvideSeriesInfo, ISearchForNewSeries
    {
        public Tuple<Series, List<Episode>> GetSeriesInfo(int tvdbSeriesId)
        {
            if (NflMetaCatalog.IsSeason(tvdbSeriesId))
            {
                return NflMetaCatalog.GetSeason(-tvdbSeriesId);
            }

            throw new SeriesNotFoundException(tvdbSeriesId);
        }

        public List<Series> SearchForNewSeriesByImdbId(string imdbId) => new List<Series>();

        public List<Series> SearchForNewSeriesByAniListId(int aniListId) => new List<Series>();

        public List<Series> SearchForNewSeriesByMyAnimeListId(int malId) => new List<Series>();

        public List<Series> SearchForNewSeriesByTmdbId(int tmdbId) => new List<Series>();

        public List<Series> SearchForNewSeries(string title)
        {
            return NflMetaCatalogSource.Load(browseOnly: true).Search(title);
        }
    }
}
