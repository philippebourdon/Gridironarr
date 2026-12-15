using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Core.Parser;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public static class NflMetaReleaseParser
    {
        public static ParsedEpisodeInfo Parse(string title, Series series, IEnumerable<Episode> games)
        {
            var game = FindGame(title, games);
            return game == null ? null : Describe(title, series, game);
        }

        internal static bool IsCommercialFree(string title)
        {
            return !string.IsNullOrWhiteSpace(title) &&
                Regex.IsMatch(Normalize(title), @"\b(?:(?:ad|commercial) ?free|(?:no|without) ?(?:ads|commercials)|(?:ads|commercials) ?removed)\b");
        }

        internal static bool IsNflTitle(string title) =>
            title != null && Regex.IsMatch(title, @"(?<![a-z0-9])nfl(?![a-z0-9])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

        internal static RemoteEpisode MapFeed(string title, IEnumerable<Episode> games)
        {
            var game = FindGame(title, games);
            if (game == null)
            {
                return null;
            }

            var parsed = Describe(title, game.Series, game);
            return new RemoteEpisode
            {
                Series = game.Series,
                Episodes = new List<Episode> { game },
                ParsedEpisodeInfo = parsed,
                Languages = parsed.Languages
            };
        }

        private static Episode FindGame(string title, IEnumerable<Episode> games)
        {
            if (string.IsNullOrWhiteSpace(title))
            {
                return null;
            }

            var normalized = Normalize(title);

            // Distinct editions must not be silently imported as the full broadcast.
            if (Regex.IsMatch(normalized, @"\b(highlights?|condensed|documentary|recap|alternate|commentary)\b"))
            {
                return null;
            }

            var dates = Regex.Matches(title, @"(?<!\d)(\d{4})[. _-](\d{2})[. _-](\d{2})(?!\d)")
                .Select(m => DateTime.TryParseExact($"{m.Groups[1]}-{m.Groups[2]}-{m.Groups[3]}", "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date) ? (DateTime?)date : null)
                .Distinct().ToList();
            if (dates.Count != 1 || !dates[0].HasValue)
            {
                return null;
            }

            var day = dates[0].Value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            var matches = games.Where(e => e.AirDate == day && !string.IsNullOrWhiteSpace(e.NflMetaGameKey) &&
                !string.IsNullOrWhiteSpace(e.NflMetaFilename) && TeamsMatch(normalized, e)).Take(2).ToList();
            return matches.Count == 1 ? matches[0] : null;
        }

        private static ParsedEpisodeInfo Describe(string title, Series series, Episode game)
        {
            return new ParsedEpisodeInfo
            {
                SeriesTitle = series.Title,
                SeriesTitleInfo = new SeriesTitleInfo { TitleWithoutYear = series.Title, Year = series.Year },
                ReleaseTitle = title,
                SeasonNumber = game.SeasonNumber,
                EpisodeNumbers = new[] { game.EpisodeNumber },
                Quality = QualityParser.ParseQuality(title),
                Languages = LanguageParser.ParseLanguages(title)
            };
        }

        public static string Rejection(Series series, IList<Episode> games, string title)
        {
            if (games == null || games.Count != 1 || games[0].SeriesId != series.Id)
            {
                return "NFL releases must identify exactly one game in this season.";
            }

            var parsed = Parse(title, series, games);
            if (parsed == null)
            {
                return "NFL release must match both teams and the exact NFLMeta game date.";
            }

            if (games[0].HasFile && !NflResolution.IsUpgrade(games[0], title, parsed.Quality.Quality))
            {
                return "NFL recording exists. Only an explicitly higher resolution is eligible.";
            }

            return null;
        }

        private static bool TeamsMatch(string title, Episode game)
        {
            var teams = game.Title.Split(" at ");
            var abbreviations = Regex.Match(Path.GetFileNameWithoutExtension(game.NflMetaFilename), @" - ([A-Za-z0-9-]+) at ([A-Za-z0-9-]+)$");
            return teams.Length == 2 && abbreviations.Success &&
                HasTeam(title, teams[0], abbreviations.Groups[1].Value) &&
                HasTeam(title, teams[1], abbreviations.Groups[2].Value);
        }

        private static bool HasTeam(string title, string name, string abbreviation)
        {
            var full = Normalize(name);
            var nickname = full.Split(' ').Last();
            return new[] { full, nickname, Normalize(abbreviation) }.Any(alias =>
                (" " + title + " ").Contains(" " + alias + " ", StringComparison.Ordinal));
        }

        private static string Normalize(string value) => Regex.Replace(value.ToLowerInvariant(), "[^a-z0-9]+", " ").Trim();
    }
}
