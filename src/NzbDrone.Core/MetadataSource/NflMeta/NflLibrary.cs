using System;
using System.IO;
using System.Text.Json;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Configuration;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public class NflLibrary
    {
        public string Root { get; set; }
        public int QualityProfileId { get; set; }
        public Guid Marker { get; set; }

        public static NflLibrary Load(IConfigService config)
        {
            var value = config.NflLibrary;
            return string.IsNullOrWhiteSpace(value) ? null : JsonSerializer.Deserialize<NflLibrary>(value);
        }

        public static bool InAppData(string path, string appData)
        {
            var folder = Resolve(new DirectoryInfo(path));
            var config = Resolve(new DirectoryInfo(appData));
            return config.PathEquals(folder) || config.IsParentPath(folder);
        }

        private static string Resolve(DirectoryInfo directory)
        {
            if (directory.Parent == null)
            {
                return directory.FullName;
            }

            var path = Path.Combine(Resolve(directory.Parent), directory.Name);
            var info = new DirectoryInfo(path);
            return info.LinkTarget == null ? path : info.ResolveLinkTarget(true).FullName;
        }

        public void Confirm(IConfigService config)
        {
            var path = Path.Combine(Root, ".gridironarr-root");
            if (!File.Exists(path))
            {
                using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
                using var writer = new StreamWriter(stream);
                writer.Write(Guid.NewGuid().ToString("N"));
            }

            Marker = ReadMarker();
            config.NflLibrary = JsonSerializer.Serialize(this);
        }

        public void Verify()
        {
            if (Marker == Guid.Empty || ReadMarker() != Marker)
            {
                throw new IOException("The selected NFL library changed. Check its mount before confirming the library again.");
            }
        }

        private Guid ReadMarker()
        {
            var file = new FileInfo(Path.Combine(Root, ".gridironarr-root"));
            if (!file.Exists || file.LinkTarget != null || file.Length != 32 ||
                !Guid.TryParseExact(File.ReadAllText(file.FullName), "N", out var marker) || marker == Guid.Empty)
            {
                throw new IOException("NFL library marker unavailable. Check the storage mount in Settings → NFLMeta.");
            }

            return marker;
        }
    }
}
