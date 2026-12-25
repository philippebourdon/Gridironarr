using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using NLog;
using NzbDrone.Common.Disk;
using NzbDrone.Common.Extensions;
using NzbDrone.Core.Download;
using NzbDrone.Core.MediaFiles.MediaInfo;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.Parser.Model;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.MediaFiles
{
    public interface INflRecordingUpgradeService
    {
        string TryUpgrade(EpisodeFile file, LocalEpisode local, DownloadClientItem download, bool copyOnly);
    }

    public class NflRecordingUpgradeService : INflRecordingUpgradeService
    {
        private static readonly object Gate = new object();
        private readonly IEpisodeService _episodes;
        private readonly IMediaFileService _files;
        private readonly IMoveEpisodeFiles _mover;
        private readonly IDiskTransferService _transfer;
        private readonly IVideoFileInfoReader _reader;
        private readonly IMediaFileAttributeService _attributes;
        private readonly Logger _logger;

        public NflRecordingUpgradeService(IEpisodeService episodes,
                                          IMediaFileService files,
                                          IMoveEpisodeFiles mover,
                                          IDiskTransferService transfer,
                                          IVideoFileInfoReader reader,
                                          IMediaFileAttributeService attributes,
                                          Logger logger)
        {
            _episodes = episodes;
            _files = files;
            _mover = mover;
            _transfer = transfer;
            _reader = reader;
            _attributes = attributes;
            _logger = logger;
        }

        public string TryUpgrade(EpisodeFile file, LocalEpisode local, DownloadClientItem download, bool copyOnly)
        {
            if (download?.Status != DownloadItemStatus.Completed || local.Episodes.Count != 1)
            {
                return "Expected a completed download for one game.";
            }

            lock (Gate)
            {
                var game = local.Episodes.Single();
                var games = _episodes.GetEpisodesByFileId(game.EpisodeFileId);
                if (games.Count != 1 || games[0].Id != game.Id || games[0].NflMetaGameKey != game.NflMetaGameKey)
                {
                    return "The library recording is shared or the game link changed.";
                }

                var current = games[0];
                var previous = current.EpisodeFile?.Value;
                var profile = local.Series.QualityProfile?.Value;
                var quality = file.Quality.Quality;
                if (previous == null || previous.SeriesId != local.Series.Id || !NflResolution.CanUpgrade(current, profile) ||
                    !profile.Items.Where(i => i.Allowed).SelectMany(i => i.GetQualities()).Contains(quality))
                {
                    return "Check the existing recording and allowed upgrade qualities.";
                }

                var rejection = NflMetaReleaseParser.Rejection(local.Series, games, download.Title) ??
                                NflMetaReleaseParser.Rejection(local.Series, games, Path.GetFileNameWithoutExtension(file.Path));
                if (rejection != null || !NflResolution.IsUpgrade(current, download.Title, quality))
                {
                    return rejection ?? "The release and video quality disagree.";
                }

                var target = _mover.GetImportPath(file, local);
                var existing = Path.GetFullPath(Path.Combine(local.Series.Path, previous.RelativePath));
                if (!local.Series.Path.IsParentPath(Path.GetFullPath(target)) ||
                    !local.Series.Path.IsParentPath(existing) ||
                    !Path.ChangeExtension(existing, Path.GetExtension(target)).PathEquals(target) ||
                    target.PathEquals(file.Path) || existing.PathEquals(file.Path) ||
                    !Matches(existing, previous.Size) || !Matches(file.Path, file.Size))
                {
                    return "Check the canonical path and sizes of both recordings.";
                }

                if (!existing.PathEquals(target) && File.Exists(target))
                {
                    return "Another file already occupies the destination. Check both recordings.";
                }

                var original = _reader.GetMediaInfo(existing);
                var candidate = _reader.GetMediaInfo(file.Path);
                var review = Validate(original, candidate, quality.Resolution);
                if (review != null)
                {
                    return review;
                }

                file.MediaInfo = candidate;
                Replace(file, local, previous, existing, target, copyOnly);
                return null;
            }
        }

        internal static string Validate(MediaInfoModel original, MediaInfoModel candidate, int resolution)
        {
            if (original == null || original.Height <= 0 || original.RunTime <= TimeSpan.Zero ||
                candidate == null || candidate.Height != resolution || candidate.Height <= original.Height ||
                candidate.Width <= original.Width || candidate.Width < resolution * 1.5)
            {
                return "Could not verify a higher video resolution matching the release.";
            }

            if (candidate.AudioStreamCount < 1 || candidate.VideoFps < 23 || candidate.VideoFps < original.VideoFps * 0.8m)
            {
                return "Check the audio and frame rate.";
            }

            if (candidate.RunTime < TimeSpan.FromMinutes(90) || candidate.RunTime < original.RunTime * 0.6)
            {
                return "The replacement is unusually short. Check that the game is complete.";
            }

            return null;
        }

        private static bool Matches(string path, long size)
        {
            var info = new FileInfo(path);
            return size > 0 && info.Exists && info.LinkTarget == null && info.Length == size;
        }

        private static byte[] Digest(string path)
        {
            using var stream = File.OpenRead(path);
            return SHA256.HashData(stream);
        }

        private void Replace(EpisodeFile file, LocalEpisode local, EpisodeFile previous, string existing, string target, bool copyOnly)
        {
            var source = file.Path;
            var prefix = target + "." + Guid.NewGuid().ToString("N");
            var pending = prefix + ".pending";
            var backup = prefix + ".bak";
            var modified = File.GetLastWriteTimeUtc(source);
            var originalModified = File.GetLastWriteTimeUtc(existing);
            var samePath = existing.PathEquals(target);
            try
            {
                // Always copy first, even in Move mode. Both originals survive verification and database failure.
                _transfer.TransferFile(source, pending, TransferMode.Copy);
                if (!Matches(pending, file.Size) || !Digest(source).SequenceEqual(Digest(pending)) ||
                    File.GetLastWriteTimeUtc(source) != modified || !Matches(existing, previous.Size) ||
                    File.GetLastWriteTimeUtc(existing) != originalModified)
                {
                    throw new IOException("NFL upgrade verification failed.");
                }

                _attributes.SetFilePermissions(pending);
                if (samePath)
                {
                    File.Replace(pending, target, backup);
                }
                else
                {
                    // Publish without overwriting even if another process created the target during the copy.
                    File.Move(pending, target);
                }

                var movedOriginal = false;
                try
                {
                    if (!Matches(target, file.Size))
                    {
                        throw new IOException("NFL replacement missing or incomplete after swap.");
                    }

                    if (!samePath)
                    {
                        File.Move(existing, backup);
                        movedOriginal = true;
                    }

                    file.Id = previous.Id;
                    file.RelativePath = local.Series.Path.GetRelativePath(target);
                    _files.Update(file);
                }
                catch
                {
                    if (samePath)
                    {
                        File.Replace(backup, target, null);
                    }
                    else
                    {
                        if (movedOriginal)
                        {
                            File.Move(backup, existing);
                        }

                        File.Delete(target);
                    }

                    throw;
                }
            }
            finally
            {
                File.Delete(pending);
            }

            // The replacement is verified and committed. Cleanup errors must not retry the import.
            try
            {
                File.Delete(backup);
                backup = null;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _logger.Warn(ex, "Upgrade imported but could not remove the temporary backup {0}", backup);
            }

            local.FileNameBeforeRename = file.RelativePath;
            local.OldFiles = new List<DeletedEpisodeFile> { new DeletedEpisodeFile(previous, backup) };
            if (!copyOnly)
            {
                try
                {
                    if (Matches(source, file.Size) && File.GetLastWriteTimeUtc(source) == modified)
                    {
                        File.Delete(source);
                    }
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                    _logger.Warn(ex, "Upgrade imported but could not remove the staged file {0}", source);
                }
            }
        }
    }
}
