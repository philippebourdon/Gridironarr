using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class NflMount
    {
        public string Path { get; set; }
        public bool ReadOnly { get; set; }
    }

    // Lists the folders the owner mounted into the container (Docker volumes),
    // so setup can offer them instead of the container's own filesystem.
    public static class NflContainerMounts
    {
        private static readonly string[] SystemPrefixes = { "/proc", "/sys", "/dev", "/etc", "/run", "/usr", "/var", "/tmp", "/opt", "/bin", "/sbin", "/lib", "/boot", "/snap" };

        public static List<NflMount> Read(string appDataFolder)
        {
            const string mountInfo = "/proc/self/mountinfo";
            if (!OperatingSystem.IsLinux() || !File.Exists(mountInfo))
            {
                return new List<NflMount>();
            }

            return Parse(File.ReadAllLines(mountInfo), appDataFolder).Where(m => Directory.Exists(m.Path)).ToList();
        }

        public static List<NflMount> Parse(IEnumerable<string> lines, string appDataFolder)
        {
            var appData = Normalize(appDataFolder);
            var mounts = new Dictionary<string, NflMount>(StringComparer.Ordinal);

            foreach (var line in lines)
            {
                var fields = line.Split(' ');
                if (fields.Length < 6)
                {
                    continue;
                }

                var path = Normalize(Unescape(fields[4]));
                if (path == "/" || SystemPrefixes.Any(p => path == p || path.StartsWith(p + "/", StringComparison.Ordinal)) ||
                    (appData != null && (path == appData || path.StartsWith(appData + "/", StringComparison.Ordinal))))
                {
                    continue;
                }

                mounts[path] = new NflMount { Path = path, ReadOnly = fields[5].Split(',').Contains("ro") };
            }

            return mounts.Values.OrderBy(m => m.Path, StringComparer.Ordinal).ToList();
        }

        private static string Normalize(string path)
        {
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            var trimmed = path.TrimEnd('/');
            return trimmed.Length == 0 ? "/" : trimmed;
        }

        // mountinfo escapes space, tab, newline and backslash as \ooo octal.
        private static string Unescape(string value)
        {
            if (!value.Contains('\\'))
            {
                return value;
            }

            var result = new StringBuilder();
            for (var i = 0; i < value.Length; i++)
            {
                if (value[i] == '\\' && i + 3 < value.Length &&
                    int.TryParse(value.AsSpan(i + 1, 3), NumberStyles.None, CultureInfo.InvariantCulture, out _))
                {
                    result.Append((char)Convert.ToInt32(value.Substring(i + 1, 3), 8));
                    i += 3;
                }
                else
                {
                    result.Append(value[i]);
                }
            }

            return result.ToString();
        }
    }
}
