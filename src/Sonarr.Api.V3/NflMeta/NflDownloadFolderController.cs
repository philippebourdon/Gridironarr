using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using NzbDrone.Core.Download;
using NzbDrone.Core.MetadataSource.NflMeta;
using NzbDrone.Core.RemotePathMappings;
using Sonarr.Http;

namespace Sonarr.Api.V3.NflMeta
{
    // Setup check: can Gridironarr see the folder where the download client
    // puts finished games for its category? Without it every import fails.
    [V3ApiController("nflmeta")]
    public class NflDownloadFolderController : Controller
    {
        private readonly IDownloadClientFactory _downloadClientFactory;
        private readonly IRemotePathMappingService _remotePathMappingService;
        private readonly IDiskProvider _disk;
        private readonly IAppFolderInfo _appFolderInfo;

        public NflDownloadFolderController(IDownloadClientFactory downloadClientFactory,
                                           IRemotePathMappingService remotePathMappingService,
                                           IDiskProvider disk,
                                           IAppFolderInfo appFolderInfo)
        {
            _downloadClientFactory = downloadClientFactory;
            _remotePathMappingService = remotePathMappingService;
            _disk = disk;
            _appFolderInfo = appFolderInfo;
        }

        [HttpGet("downloadclient/{id:int}/check")]
        public IActionResult Check(int id)
        {
            var definition = _downloadClientFactory.Find(id);
            if (definition == null)
            {
                return NotFound(new { Message = "That download client no longer exists." });
            }

            var host = (string)definition.Settings.GetType().GetProperty("Host")?.GetValue(definition.Settings);
            var category = (string)definition.Settings.GetType().GetProperty("TvCategory")?.GetValue(definition.Settings);
            var inContainer = global::System.IO.File.Exists("/.dockerenv") || global::System.IO.File.Exists("/run/.containerenv");
            var mounts = inContainer ? NflContainerMounts.Read(_appFolderInfo.AppDataFolder).Select(m => new { m.Path, m.ReadOnly }).ToList() : null;

            DownloadClientInfo status;
            try
            {
                status = _downloadClientFactory.GetInstance(definition).GetStatus();
            }
            catch (Exception ex)
            {
                return Ok(new { definition.Name, Host = host, Category = category, Reachable = false, Message = ex.Message, InContainer = inContainer, Mounts = mounts });
            }

            if (status.OutputRootFolders == null || status.OutputRootFolders.Count == 0)
            {
                return Ok(new { definition.Name, Host = host, Category = category, Reachable = true, CategoryFound = false, InContainer = inContainer, Mounts = mounts });
            }

            var local = status.OutputRootFolders[0];
            var remote = _remotePathMappingService.RemapLocalToRemote(host, local);
            var visible = local.IsValid && _disk.FolderExists(local.FullPath);

            // A new category folder is created by the client on its first download.
            // Accept it only when the folder directly above it (the client's completed
            // folder) already exists and is writable here, inside a mounted folder when
            // running in a container. Walking further up would accept a wrong mapping,
            // for example /downloads/complete/gridironarr when only the completed folder
            // is mounted at /downloads.
            var pending = false;
            if (!visible && local.IsValid)
            {
                var trimmed = local.FullPath.TrimEnd('/');
                var slash = trimmed.LastIndexOf('/');
                if (slash > 0)
                {
                    var parent = trimmed.Substring(0, slash);
                    var onMount = mounts == null || mounts.Any(m => !m.ReadOnly && (parent == m.Path.TrimEnd('/') || parent.StartsWith(m.Path.TrimEnd('/') + "/")));
                    pending = onMount && _disk.FolderExists(parent) && _disk.FolderWritable(parent);
                }
            }

            // Likely matches: the end of the client's path found inside a mounted
            // folder, for example /downloads/complete/gridironarr -> /downloads/gridironarr
            // when only the completed folder is mapped. Longest match first.
            var candidates = new List<string>();
            if (!visible && !pending && mounts != null)
            {
                var parts = remote.FullPath.Split('/', StringSplitOptions.RemoveEmptyEntries);
                for (var take = parts.Length; take >= 1; take--)
                {
                    var suffix = string.Join("/", parts.Skip(parts.Length - take));
                    foreach (var mount in mounts.Where(m => !m.ReadOnly))
                    {
                        var path = mount.Path.TrimEnd('/') + "/" + suffix;
                        if (_disk.FolderExists(path) && !candidates.Contains(path))
                        {
                            candidates.Add(path);
                        }
                    }
                }
            }

            return Ok(new
            {
                definition.Name,
                Host = host,
                Category = category,
                Reachable = true,
                CategoryFound = true,
                RemotePath = remote.FullPath,
                LocalPath = local.FullPath,
                Mapped = remote.FullPath != local.FullPath,
                Visible = visible,
                Writable = visible ? _disk.FolderWritable(local.FullPath) : pending,
                Pending = pending,
                Candidates = candidates,
                InContainer = inContainer,
                Mounts = mounts
            });
        }
    }
}
