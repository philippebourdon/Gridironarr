using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class NflLibraryScanResult
    {
        public string Path { get; set; }
        public bool Exists { get; set; }

        // False when the folder is inside the container's own filesystem rather
        // than a mounted volume, so anything saved there is lost on recreate.
        public bool OnMountedVolume { get; set; }
        public bool ReadOnly { get; set; }
        public int SeasonFolders { get; set; }
        public int Recordings { get; set; }
        public int OtherVideos { get; set; }

        // Of OtherVideos, those inside an "NFL YYYY" season folder. Gridironarr can
        // match these by teams and date, then rename them with Preview Rename.
        public int OtherInSeasonFolders { get; set; }
        public List<string> OtherExamples { get; set; } = new List<string>();
        public bool Truncated { get; set; }
    }

    // Read-only look at a candidate library folder for the setup wizard, so the
    // owner can see whether it holds their recordings before confirming it.
    public static class NflLibraryScan
    {
        public const int MaxFiles = 20000;

        private static readonly HashSet<string> VideoExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".mkv", ".mp4", ".m4v", ".avi", ".ts", ".mov", ".wmv", ".mpg", ".mpeg"
        };

        private static readonly Regex SeasonFolder = new Regex(@"^NFL \d{4}$", RegexOptions.Compiled);

        // Gridironarr's canonical name: "NFL 2025 - S14E07 - 2025-12-07 - PIT at BAL.mkv".
        private static readonly Regex CanonicalName = new Regex(@"^NFL \d{4} - S\d{2}E\d{2,3} - \d{4}-\d{2}-\d{2} - ", RegexOptions.Compiled);

        public static NflLibraryScanResult Scan(string path, IReadOnlyCollection<NflMount> mounts)
        {
            var normalized = string.IsNullOrWhiteSpace(path) ? null : path.Trim().TrimEnd('/');
            if (normalized is { Length: 0 })
            {
                normalized = "/";
            }

            var result = new NflLibraryScanResult { Path = normalized };
            if (normalized == null || !Directory.Exists(normalized))
            {
                return result;
            }

            result.Exists = true;

            var mount = mounts?
                .Where(m => normalized == m.Path || normalized.StartsWith(m.Path.TrimEnd('/') + "/", StringComparison.Ordinal))
                .OrderByDescending(m => m.Path.Length)
                .FirstOrDefault();

            // Outside Linux containers there is no mount list; treat the folder as real storage.
            result.OnMountedVolume = mounts == null || mounts.Count == 0 || mount != null;
            result.ReadOnly = mount?.ReadOnly ?? false;

            var options = new EnumerationOptions
            {
                IgnoreInaccessible = true,
                RecurseSubdirectories = true,
                MaxRecursionDepth = 3,
                AttributesToSkip = FileAttributes.System
            };

            try
            {
                result.SeasonFolders = Directory.EnumerateDirectories(normalized, "*", new EnumerationOptions { IgnoreInaccessible = true })
                    .Count(d => SeasonFolder.IsMatch(System.IO.Path.GetFileName(d)));

                var seen = 0;
                foreach (var file in Directory.EnumerateFiles(normalized, "*", options))
                {
                    if (++seen > MaxFiles)
                    {
                        result.Truncated = true;
                        break;
                    }

                    if (!VideoExtensions.Contains(System.IO.Path.GetExtension(file)))
                    {
                        continue;
                    }

                    var name = System.IO.Path.GetFileName(file);
                    if (CanonicalName.IsMatch(name))
                    {
                        result.Recordings++;
                    }
                    else
                    {
                        result.OtherVideos++;
                        var relative = System.IO.Path.GetRelativePath(normalized, file);
                        var top = relative.Split(System.IO.Path.DirectorySeparatorChar)[0];
                        if (top != relative && SeasonFolder.IsMatch(top))
                        {
                            result.OtherInSeasonFolders++;
                        }

                        if (result.OtherExamples.Count < 3)
                        {
                            result.OtherExamples.Add(name);
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // Partial counts are still useful; the confirm step checks write access.
                result.Truncated = true;
            }

            return result;
        }
    }
}
