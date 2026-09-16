using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class NflMetaCatalog
    {
        public List<NflMetaGame> Games { get; set; }

        public static bool IsSeason(int id) => id <= -1920 && id >= -2100;

        public static Tuple<Series, List<Episode>> GetSeason(int year)
        {
            var path = Environment.GetEnvironmentVariable("GRIDIRONARR_CATALOG_FILE");
            if (string.IsNullOrWhiteSpace(path))
            {
                throw new InvalidOperationException("Configure GRIDIRONARR_CATALOG_FILE with an NFLMeta provider catalogue snapshot.");
            }

            var catalog = JsonConvert.DeserializeObject<NflMetaCatalog>(File.ReadAllText(path)) ?? throw new InvalidDataException("Invalid NFLMeta catalogue.");
            var episodes = catalog.ToEpisodes(year);
            var title = $"NFL {year}";
            var series = new Series
            {
                TvdbId = -year,
                Title = title,
                TitleSlug = $"nfl-{year}",
                CleanTitle = title.CleanSeriesTitle(),
                SortTitle = title,
                Year = year,
                Overview = "NFL season. Powered by NFLMeta. Manual searches and approved imports only.",
                Ratings = new Ratings(),
                Runtime = 180,
                SeriesType = SeriesTypes.Standard,
                Status = SeriesStatusType.Continuing,
                SeasonFolder = true,
                Monitored = false,
                Seasons = episodes.Select(e => e.SeasonNumber).Distinct().OrderBy(n => n)
                    .Select(n => new Season { SeasonNumber = n, Monitored = false }).ToList()
            };
            return Tuple.Create(series, episodes);
        }

        public List<Episode> ToEpisodes(int year)
        {
            if (year < 1920 || year > 2100 || Games == null || Games.Count == 0 || Games.Any(g => g == null))
            {
                throw new InvalidDataException("Invalid or empty NFLMeta catalogue.");
            }

            var all = Games.Select(g => g.ToEpisode()).ToList();
            if (Games.Select(g => g.Key).Distinct().Count() != Games.Count ||
                Games.Select(g => g.Filename).Distinct().Count() != Games.Count ||
                Games.Select((g, i) => $"{g.Year}:{all[i].SeasonNumber}:{all[i].EpisodeNumber}").Distinct().Count() != Games.Count)
            {
                throw new InvalidDataException("Duplicate NFLMeta identity or Plex slot.");
            }

            var selected = all.Where((e, i) => Games[i].Year == year).ToList();
            if (selected.Count == 0)
            {
                throw new InvalidDataException("The selected NFL season is absent from the provider catalogue.");
            }

            return selected;
        }
    }

    public class NflMetaGame
    {
        public string Key { get; set; }
        public int Year { get; set; }
        public string Title { get; set; }
        public string Date { get; set; }
        public string Filename { get; set; }

        public Episode ToEpisode()
        {
            var match = Regex.Match(Filename ?? string.Empty,
                @"^NFL (?<year>\d{4})/Season (?<season>\d{2})/NFL \k<year> - S\k<season>E(?<episode>\d{2,}) - (?<date>\d{4}-\d{2}-\d{2}) - (?<away>[A-Za-z0-9-]+) at (?<home>[A-Za-z0-9-]+)\.mkv$");
            if (!Regex.IsMatch(Key ?? string.Empty, @"^game-(reg|post)-[1-9]\d*$") || !match.Success ||
                Year < 1920 || Year > 2100 || match.Groups["year"].Value != Year.ToString(CultureInfo.InvariantCulture) ||
                match.Groups["date"].Value != Date || string.IsNullOrWhiteSpace(Title) || Title.Split(" at ").Length != 2 || Title.Split(" at ").Any(string.IsNullOrWhiteSpace) ||
                string.Equals(match.Groups["away"].Value, match.Groups["home"].Value, StringComparison.OrdinalIgnoreCase) ||
                !DateTime.TryParseExact(Date, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            {
                throw new InvalidDataException("Invalid NFLMeta identity, date, or canonical filename.");
            }

            var season = int.Parse(match.Groups["season"].Value, CultureInfo.InvariantCulture);
            var episode = int.Parse(match.Groups["episode"].Value, CultureInfo.InvariantCulture);
            if (episode < 1 || (Key.StartsWith("game-reg-", StringComparison.Ordinal) ? season < 1 || season > 30 : season < 89 || season > 94))
            {
                throw new InvalidDataException("Invalid NFLMeta regular-season or playoff slot.");
            }

            return new Episode
            {
                NflMetaGameKey = Key,
                NflMetaFilename = Filename,
                Title = Title,
                SeasonNumber = season,
                EpisodeNumber = episode,
                AirDate = Date,
                AirDateUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc),
                Overview = $"{Title}, {Date}. NFLMeta {Key}. Kickoff time is not supplied by this catalogue.",
                Ratings = new Ratings(),
                Runtime = 180,
                Monitored = false
            };
        }
    }
}
