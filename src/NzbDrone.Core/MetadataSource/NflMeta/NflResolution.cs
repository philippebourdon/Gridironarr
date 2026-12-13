using System;
using System.Linq;
using System.Text.RegularExpressions;
using NzbDrone.Core.Profiles.Qualities;
using NzbDrone.Core.Qualities;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    internal static class NflResolution
    {
        private static int Existing(Episode game)
        {
            var file = game.EpisodeFile?.Value;
            var height = file?.MediaInfo?.Height ?? 0;

            // A cropped 1080p recording must not be treated as a 720p upgrade opportunity.
            var measured = height switch
            {
                > 1080 => 2160,
                > 720 => 1080,
                > 576 => 720,
                > 480 => 576,
                > 0 => 480,
                _ => 0
            };
            return Math.Max(measured, file?.Quality?.Quality?.Resolution ?? 0);
        }

        public static bool CanUpgrade(Episode game, QualityProfile profile)
        {
            if (profile?.UpgradeAllowed != true)
            {
                return false;
            }

            var resolution = Existing(game);
            return resolution > 0 && profile.Items.Where(i => i.Allowed).SelectMany(i => i.GetQualities())
                .Any(q => q.Resolution > resolution);
        }

        public static bool IsUpgrade(Episode game, string title, Quality candidate)
        {
            var resolution = Existing(game);
            if (resolution == 0 || candidate == null || candidate.Resolution <= resolution)
            {
                return false;
            }

            var labels = Regex.Matches(title, @"(?<![a-z0-9])(?:(480|576|720|1080|2160)[pi]|(4k))(?![a-z0-9])", RegexOptions.IgnoreCase)
                .Select(m => m.Groups[2].Success ? "2160" : m.Groups[1].Value).Distinct().ToList();
            return labels.Count == 1 && labels[0] == candidate.Resolution.ToString();
        }
    }
}
