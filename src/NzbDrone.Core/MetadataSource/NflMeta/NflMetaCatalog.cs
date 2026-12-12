using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Core.MediaCover;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class NflMetaCatalog
    {
        public List<NflMetaGame> Games { get; set; }
        public List<NflMetaSeasonArtwork> Seasons { get; set; } = new List<NflMetaSeasonArtwork>();

        public static bool IsSeason(int id) => id <= -1920 && id >= -2100;

        public static Tuple<Series, List<Episode>> GetSeason(int year)
        {
            return NflMetaCatalogSource.Load().CreateSeason(year);
        }

        public Tuple<Series, List<Episode>> CreateSeason(int year)
        {
            var episodes = ToEpisodes(year);
            var title = $"NFL {year}";
            var artwork = Seasons?.SingleOrDefault(s => s.Year == year);
            var series = new Series
            {
                TvdbId = -year,
                TvRageId = -year,
                Title = title,
                TitleSlug = $"nfl-{year}",
                CleanTitle = title.CleanSeriesTitle(),
                SortTitle = title,
                Year = year,
                Overview = "NFL season. Powered by NFLMeta. Automatic searches target monitored games without recordings.",
                Ratings = new Ratings(),
                Images = artwork?.ToImages() ?? new List<MediaCover.MediaCover>(),
                Runtime = 180,
                SeriesType = SeriesTypes.Standard,
                Status = SeriesStatusType.Continuing,
                SeasonFolder = true,
                Monitored = false,
                Seasons = episodes.Select(e => e.SeasonNumber).Distinct().OrderBy(n => n)
                    .Select(n => new Season { SeasonNumber = n, Monitored = false, Images = artwork?.Groups?.SingleOrDefault(g => g.Number == n)?.ToImages() ?? new List<MediaCover.MediaCover>() }).ToList()
            };
            return Tuple.Create(series, episodes);
        }

        public List<Series> Search(string query)
        {
            var years = SearchGames(query).Select(g => g.Year).Distinct().OrderByDescending(y => y).Take(100);
            return years.Select(y => new NflMetaCatalog { Games = Games.Where(g => g.Year == y).ToList(), Seasons = Seasons }.CreateSeason(y).Item1).ToList();
        }

        public List<NflMetaGame> SearchGames(string query)
        {
            var tokens = Regex.Matches((query ?? string.Empty).ToLowerInvariant(), @"[a-z0-9]+")
                .Cast<Match>().Select(m => m.Value).Where(t => t != "nfl" && t != "at" && t != "vs").ToArray();
            if (tokens.Length == 0 && string.IsNullOrWhiteSpace(query))
            {
                return new List<NflMetaGame>();
            }

            Validate();

            // A team query discovers complete NFL seasons; it must not publish a
            // partial season that would drop the other teams on the next refresh.
            return Games.Where(g =>
            {
                var words = Regex.Matches($"{g.Year} {g.Title} {g.Filename}".ToLowerInvariant(), @"[a-z0-9]+")
                    .Cast<Match>().Select(m => m.Value).ToHashSet();
                return tokens.All(t => t.Length == 4 && int.TryParse(t, out var year) && year >= 1920 && year <= 2100
                    ? g.Year == year
                    : words.Contains(t));
            }).OrderByDescending(g => g.Year).ThenBy(g => g.Date).ThenBy(g => g.Filename).ToList();
        }

        public void Validate()
        {
            if (Games == null || Games.Count == 0 || Games.Any(g => g == null))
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

    public class NflMetaArtwork
    {
        public string Poster { get; set; }
        public string Background { get; set; }

        public List<MediaCover.MediaCover> ToImages()
        {
            var images = new List<MediaCover.MediaCover>();
            foreach (var pair in new[] { (Poster, MediaCoverTypes.Poster), (Background, MediaCoverTypes.Fanart) })
            {
                if (string.IsNullOrEmpty(pair.Item1))
                {
                    continue;
                }

                // Artwork has no customer credentials and only uses published NFLMeta assets.
                if (!Regex.IsMatch(pair.Item1, @"\Ahttps://plex\.nflmeta\.org/api/artwork/[a-f0-9]{64}\.jpg\z"))
                {
                    throw new InvalidDataException("Invalid NFLMeta artwork URL.");
                }

                images.Add(new MediaCover.MediaCover(pair.Item2, pair.Item1));
            }

            return images;
        }
    }

    public class NflMetaSeasonArtwork : NflMetaArtwork
    {
        public int Year { get; set; }
        public List<NflMetaGroupArtwork> Groups { get; set; } = new List<NflMetaGroupArtwork>();
    }

    public class NflMetaGroupArtwork : NflMetaArtwork
    {
        public int Number { get; set; }
        public string Title { get; set; }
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
