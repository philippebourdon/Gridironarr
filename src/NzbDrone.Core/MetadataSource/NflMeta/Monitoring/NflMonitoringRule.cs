using System;
using NzbDrone.Core.Datastore;

namespace NzbDrone.Core.MetadataSource.NflMeta.Monitoring
{
    public enum NflMonitoringRuleKind
    {
        // Games matching the year range and optional week and team.
        Games = 0,

        // One game identified by its NFLMeta key.
        Game = 1,

        // A game the owner turned off although a broader rule covers it.
        Exclude = 2
    }

    public class NflMonitoringRule : ModelBase
    {
        public NflMonitoringRuleKind Kind { get; set; }

        // Inclusive. A null ToYear includes every later season, including
        // seasons NFLMeta has not published yet.
        public int? FromYear { get; set; }
        public int? ToYear { get; set; }
        public int? Week { get; set; }

        // NFLMeta franchise code from the canonical filename, such as LV or NE.
        public string Team { get; set; }
        public string GameKey { get; set; }
        public DateTime Added { get; set; }

        public bool Matches(NflGameInfo game)
        {
            switch (Kind)
            {
                case NflMonitoringRuleKind.Game:
                case NflMonitoringRuleKind.Exclude:
                    return string.Equals(GameKey, game.GameKey, StringComparison.Ordinal);
                case NflMonitoringRuleKind.Games:
                    if (FromYear.HasValue && game.Year < FromYear.Value)
                    {
                        return false;
                    }

                    if (ToYear.HasValue && game.Year > ToYear.Value)
                    {
                        return false;
                    }

                    if (Week.HasValue && game.Week != Week.Value)
                    {
                        return false;
                    }

                    return string.IsNullOrEmpty(Team) || game.Involves(Team);
                default:
                    return false;
            }
        }

        public bool SameScope(NflMonitoringRule other)
        {
            return Kind == other.Kind && FromYear == other.FromYear && ToYear == other.ToYear &&
                   Week == other.Week &&
                   string.Equals(Team ?? string.Empty, other.Team ?? string.Empty, StringComparison.OrdinalIgnoreCase) &&
                   string.Equals(GameKey ?? string.Empty, other.GameKey ?? string.Empty, StringComparison.Ordinal);
        }
    }
}
