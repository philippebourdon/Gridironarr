using System;
using System.Globalization;
using Newtonsoft.Json.Linq;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    internal static class NflSchedule
    {
        public static bool RecentMissing(Episode game, DateTime now) =>
            !string.IsNullOrWhiteSpace(game.NflMetaGameKey) && !game.HasFile && game.AirDateUtc > now.AddDays(-7);

        public static bool CanGrab(Episode game, DateTime now)
        {
            return !string.IsNullOrWhiteSpace(game.NflMetaGameKey) &&
                   game.AirDateUtc <= now && (game.NflGameStatus == "final" || game.NflGameStatus == "result");
        }

        public static string Key(JToken row)
        {
            return (bool?)row["isPlayoff"] == true
                ? $"game-post-{(int?)row["playoffGameId"] ?? (int?)row["id"]}"
                : $"game-reg-{(int?)row["id"]}";
        }

        public static DateTime? Kickoff(string timestamp)
        {
            if (timestamp == null || !System.Text.RegularExpressions.Regex.IsMatch(timestamp, @"T.*(Z|[+-]\d\d:\d\d)$") ||
                !DateTimeOffset.TryParse(timestamp, CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                return null;
            }

            return time.UtcDateTime;
        }

        public static void Apply(Episode game, JToken row, JToken live, DateTime now)
        {
            var day = DateTime.ParseExact(game.AirDate, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None);
            var confirmedKickoff = game.NflGameStatus == "final" ? game.NflKickoffUtc : null;
            game.NflScheduleCheckedUtc = now;
            game.NflKickoffUtc = null;
            game.NflGameStatus = "unknown";
            game.AirDateUtc = DateTime.SpecifyKind(day, DateTimeKind.Utc);
            if (row != null && Key(row) == game.NflMetaGameKey && (string)row["gameDate"] == game.AirDate)
            {
                var kickoff = Kickoff((string)row["kickoffAt"]);
                if (kickoff.HasValue && Math.Abs((kickoff.Value - day).TotalHours) <= 36)
                {
                    game.NflKickoffUtc = kickoff;
                }

                game.NflGameStatus = "scheduled";
                if (live != null)
                {
                    ApplyLive(game, live, now);
                }
                else if (confirmedKickoff.HasValue && confirmedKickoff == game.NflKickoffUtc)
                {
                    game.NflGameStatus = "final";
                }
                else if (day < now.Date.AddDays(-2) && (int?)row["homeScore"] >= 0 && (int?)row["awayScore"] >= 0 &&
                         ((int?)row["homeScore"] > 0 || (int?)row["awayScore"] > 0))
                {
                    // The live feed rotates. Historical schedules publish results without a completed field.
                    game.NflGameStatus = "result";
                }
            }

            RestoreTiming(game);
        }

        public static void ApplyLive(Episode game, JToken live, DateTime now)
        {
            var kickoff = Kickoff((string)live["kickoff_at"]);
            var detail = (string)live["status_detail"] ?? string.Empty;
            var phase = (string)live["phase"];
            if (kickoff == null || kickoff != game.NflKickoffUtc ||
                System.Text.RegularExpressions.Regex.IsMatch(detail, "postpon|cancel|suspend|delay|abandon|forfeit", System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            {
                game.NflGameStatus = "unknown";
            }
            else if (phase == "post" && (bool?)live["completed"] == true && kickoff <= now)
            {
                game.NflGameStatus = "final";
            }
            else
            {
                game.NflGameStatus = phase == "in" ? "inProgress" : "scheduled";
            }
        }

        public static void RestoreTiming(Episode game)
        {
            if (game.NflMetaGameKey == null)
            {
                return;
            }

            if (game.NflKickoffUtc.HasValue)
            {
                game.AirDateUtc = game.NflKickoffUtc;
            }

            game.Overview = $"{game.Title}, {game.AirDate}. NFLMeta {game.NflMetaGameKey}.";
        }
    }
}
