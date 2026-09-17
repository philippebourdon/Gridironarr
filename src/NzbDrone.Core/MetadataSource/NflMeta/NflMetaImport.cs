using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;

namespace NzbDrone.Core.MetadataSource.NflMeta
{
    public static class NflMetaImport
    {
        private static readonly object ImportLock = new object();

        // The receipt is written before publishing the destination. It permits recovery
        // after a crash between the atomic file move and Sonarr's database insert.
        public static void Copy(string source, string destination, string gameKey, string journalDirectory)
        {
            lock (ImportLock)
            {
                var logicalSource = Path.GetFullPath(source);
                var logicalDestination = Path.GetFullPath(destination);
                source = MapSharedPath(logicalSource, true);
                destination = MapSharedPath(logicalDestination, false);
                RejectLinks(source);
                RejectLinks(destination);
                Directory.CreateDirectory(journalDirectory);
                var receiptPath = Path.Combine(journalDirectory, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(destination))) + ".json");
                var hash = Checksum(source);
                var expected = JsonConvert.SerializeObject(new { Source = source, Destination = destination, Game = gameKey, Sha256 = hash });
                if (File.Exists(receiptPath))
                {
                    if (File.ReadAllText(receiptPath) != expected)
                    {
                        var previous = JsonConvert.DeserializeObject<ImportReceipt>(File.ReadAllText(receiptPath));
                        var destinationMatches = File.Exists(destination) && Checksum(destination) == hash;

                        // SAB can create a suffixed folder (for example, `.1`) when a
                        // completed job is retried. If the old source is gone, the
                        // receipt is stale rather than evidence of a changed file.
                        // Recover only when the current source is unchanged and any
                        // published destination already matches its checksum.
                        if (previous == null || File.Exists(previous.Source) || (!destinationMatches && File.Exists(destination)))
                        {
                            throw new IOException("NFL import receipt differs; review the source and destination before retrying.");
                        }

                        File.Delete(receiptPath);
                        RemoveAbandonedPartials(source, destination);
                    }
                }
                else
                {
                    if (File.Exists(destination))
                    {
                        throw new IOException("NFL import refuses an existing destination without its own matching receipt.");
                    }

                    using var receipt = new FileStream(receiptPath, FileMode.CreateNew, FileAccess.Write, FileShare.None);
                    var bytes = Encoding.UTF8.GetBytes(expected);
                    receipt.Write(bytes);
                    receipt.Flush(true);
                }

                if (File.Exists(destination))
                {
                    if (Checksum(destination) != hash)
                    {
                        throw new IOException("NFL destination differs from the interrupted import receipt; refusing overwrite.");
                    }

                    return;
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                RemoveAbandonedPartials(source, destination);

                var temporary = destination + ".gridironarr-" + Guid.NewGuid().ToString("N") + ".partial";
                try
                {
                    using (var input = File.OpenRead(source))
                    using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        input.CopyTo(output);
                        output.Flush(true);
                    }

                    if (Checksum(temporary) != hash)
                    {
                        throw new IOException("NFL destination changed while publishing; import was not published.");
                    }

                    File.Move(temporary, destination, false);
                }
                finally
                {
                    if (File.Exists(temporary))
                    {
                        File.Delete(temporary);
                    }
                }
            }
        }

        public static void Move(string source, string destination, string gameKey, string journalDirectory)
        {
            lock (ImportLock)
            {
                var logicalSource = Path.GetFullPath(source);
                var logicalDestination = Path.GetFullPath(destination);
                if (logicalSource == logicalDestination)
                {
                    throw new IOException("NFL source and destination must be different.");
                }

                source = MapSharedPath(logicalSource, true);
                destination = MapSharedPath(logicalDestination, false);
                RejectLinks(source);
                RejectLinks(destination);
                if (File.Exists(destination))
                {
                    throw new IOException("NFL import refuses to overwrite an existing destination.");
                }

                Directory.CreateDirectory(Path.GetDirectoryName(destination));
                File.Move(source, destination, false);
            }
        }

        private static string MapSharedPath(string path, bool source)
        {
            var sharedRoot = Environment.GetEnvironmentVariable("GRIDIRONARR_SHARED_USER_ROOT");
            var relativeRoot = Environment.GetEnvironmentVariable(source
                ? "GRIDIRONARR_SHARED_SOURCE_ROOT"
                : "GRIDIRONARR_SHARED_DESTINATION_ROOT");
            var logicalRoot = source ? "/sab-downloads" : "/nfl-library";

            if (string.IsNullOrWhiteSpace(sharedRoot) || string.IsNullOrWhiteSpace(relativeRoot) ||
                !path.StartsWith(logicalRoot + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                return path;
            }

            return Path.Combine(sharedRoot, relativeRoot, path.Substring(logicalRoot.Length + 1));
        }

        private static string Checksum(string path)
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 1024 * 1024, FileOptions.SequentialScan);
            using var algorithm = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1024 * 1024];
            int read;
            while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
            {
                algorithm.AppendData(buffer, 0, read);
            }

            return Convert.ToHexString(algorithm.GetHashAndReset());
        }

        private static void RemoveAbandonedPartials(string source, string destination)
        {
            RemoveAbandonedPartialsInDirectory(Path.GetDirectoryName(source), Path.GetFileName(source));

            // Clean up partials created by older builds that staged directly
            // in the destination directory.
            RemoveAbandonedPartialsInDirectory(Path.GetDirectoryName(destination), Path.GetFileName(destination));
        }

        private static void RemoveAbandonedPartialsInDirectory(string directory, string filename)
        {
            if (directory == null || filename == null || !Directory.Exists(directory))
            {
                return;
            }

            foreach (var partial in Directory.GetFiles(directory, filename + ".gridironarr-*.partial"))
            {
                File.Delete(partial);
            }
        }

        private sealed class ImportReceipt
        {
            public string Source { get; set; }
        }

        private static void RejectLinks(string path)
        {
            for (var current = path; !string.IsNullOrEmpty(current); current = Path.GetDirectoryName(current))
            {
                if ((File.Exists(current) || Directory.Exists(current)) && (File.GetAttributes(current) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new IOException("NFL imports require real paths without symbolic links.");
                }
            }
        }
    }
}
