using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public static class NflMetaSearchQueries
    {
        public static string[] Game(Episode game)
        {
            var date = DateTime.ParseExact(game.AirDate, "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var teams = game.Title.Split(" at ");
            if (teams.Length != 2)
            {
                throw new InvalidDataException("NFLMeta matchup must identify both teams.");
            }

            // Release names vary between full names/nicknames, at/vs, team order,
            // and date punctuation. Match the exact game after fetching candidates.
            var names = teams.Select(t => t.Split(' ').Last()).ToArray();
            var queries = new List<string>
            {
                $"NFL {date.Year} {names[0]} {names[1]}",
                $"NFL {date.Year} {names[1]} {names[0]}"
            };
            var codes = Regex.Match(Path.GetFileNameWithoutExtension(game.NflMetaFilename ?? string.Empty), @" - ([A-Za-z0-9-]+) at ([A-Za-z0-9-]+)$");
            if (codes.Success)
            {
                queries.Add($"NFL {date.Year} {codes.Groups[1].Value} {codes.Groups[2].Value}");
                queries.Add($"NFL {date.Year} {codes.Groups[2].Value} {codes.Groups[1].Value}");
            }

            return queries.Distinct().ToArray();
        }

        public static string[] Week(IEnumerable<Episode> games)
        {
            // Query each broadcast date once, including timezone-shifted uploads.
            // Never send the provider's week/playoff slot as a TV season number.
            return games.Select(g => DateTime.ParseExact(g.AirDate, "yyyy-MM-dd", CultureInfo.InvariantCulture))
                .SelectMany(date => new[] { date.AddDays(-1), date, date.AddDays(1) })
                .Distinct().OrderBy(date => date)
                .Select(date => "NFL " + date.ToString("yyyy.MM.dd", CultureInfo.InvariantCulture)).ToArray();
        }
    }
}
