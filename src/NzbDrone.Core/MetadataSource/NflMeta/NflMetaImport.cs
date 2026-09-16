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
                source = Path.GetFullPath(source);
                destination = Path.GetFullPath(destination);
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
                        throw new IOException("NFL import receipt differs; review the source and destination before retrying.");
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
                var temporary = destination + ".gridironarr-" + Guid.NewGuid().ToString("N") + ".partial";
                try
                {
                    using (var input = File.OpenRead(source))
                    using (var output = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                    {
                        input.CopyTo(output);
                        output.Flush(true);
                    }

                    if (Checksum(temporary) != hash || Checksum(source) != hash)
                    {
                        throw new IOException("NFL source changed while copying; import was not published.");
                    }

                    // Never replace an existing file, including a file created concurrently.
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
                // Copy validates the source and published destination and refuses replacements.
                // Remove the source only after the destination is safely published.
                Copy(source, destination, gameKey, journalDirectory);
                if (Path.GetFullPath(source) == Path.GetFullPath(destination))
                {
                    throw new IOException("NFL source and destination must be different.");
                }

                RejectLinks(source);
                RejectLinks(destination);
                if (Checksum(source) != Checksum(destination))
                {
                    throw new IOException("NFL files changed before move completion; source retained.");
                }

                File.Delete(source);
            }
        }

        private static string Checksum(string path)
        {
            using var stream = File.OpenRead(path);
            using var algorithm = SHA256.Create();
            return Convert.ToHexString(algorithm.ComputeHash(stream));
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
