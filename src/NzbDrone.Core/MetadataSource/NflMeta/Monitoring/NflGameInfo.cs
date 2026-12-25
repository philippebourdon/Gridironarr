using System;
using System.Text.RegularExpressions;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta.Monitoring
{
    public class NflGameInfo
    {
        private static readonly Regex Matchup = new Regex(@" - (?<away>[A-Za-z0-9-]+) at (?<home>[A-Za-z0-9-]+)\.[A-Za-z0-9]+$", RegexOptions.Compiled);

        public string GameKey { get; set; }
        public int Year { get; set; }
        public int Week { get; set; }
        public string AwayTeam { get; set; }
        public string HomeTeam { get; set; }
        public string AwayName { get; set; }
        public string HomeName { get; set; }

        public bool Involves(string team)
        {
            return string.Equals(AwayTeam, team, StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(HomeTeam, team, StringComparison.OrdinalIgnoreCase);
        }

        public static NflGameInfo From(Episode episode, int year)
        {
            if (string.IsNullOrEmpty(episode?.NflMetaGameKey))
            {
                return null;
            }

            var info = new NflGameInfo { GameKey = episode.NflMetaGameKey, Year = year, Week = episode.SeasonNumber };
            var match = Matchup.Match(episode.NflMetaFilename ?? string.Empty);
            if (match.Success)
            {
                info.AwayTeam = match.Groups["away"].Value.ToUpperInvariant();
                info.HomeTeam = match.Groups["home"].Value.ToUpperInvariant();
            }

            var names = (episode.Title ?? string.Empty).Split(" at ");
            if (names.Length == 2)
            {
                info.AwayName = names[0].Trim();
                info.HomeName = names[1].Trim();
            }

            return info;
        }
    }
}
