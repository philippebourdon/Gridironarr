using System;
using System.IO;
using System.Linq;
using NzbDrone.Common.Disk;
using NzbDrone.Core.Localization;
using NzbDrone.Core.Tv;

namespace NzbDrone.Core.HealthCheck.Checks
{
    public class MountCheck : HealthCheckBase
    {
        private readonly IDiskProvider _diskProvider;
        private readonly ISeriesService _seriesService;

        public MountCheck(IDiskProvider diskProvider, ISeriesService seriesService, ILocalizationService localizationService)
            : base(localizationService)
        {
            _diskProvider = diskProvider;
            _seriesService = seriesService;
        }

        internal static bool IsBrowseOnlyPath(string path, string browseRoot)
        {
            if (string.IsNullOrWhiteSpace(browseRoot) || !Path.IsPathRooted(browseRoot))
            {
                return false;
            }

            var root = Path.GetFullPath(browseRoot).TrimEnd(Path.DirectorySeparatorChar);
            var fullPath = Path.GetFullPath(path);
            return fullPath == root || fullPath.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
        }

        public override HealthCheck Check()
        {
            // Not best for optimization but due to possible symlinks and junctions, we get mounts based on series path so internals can handle mount resolution.
            var mounts = _seriesService.GetAllSeriesPaths()
                .Select(p => new Tuple<IMount, string>(_diskProvider.GetMount(p.Value), p.Value))
                .Where(m => m.Item1 is { MountOptions.IsReadOnly: true })
                .ToList();

            // Only the explicitly designated browse-only root is informational.
            // Any other read-only destination must remain an actionable error.
            var browseRoot = Environment.GetEnvironmentVariable("GRIDIRONARR_READ_ONLY_LIBRARY");
            var expected = mounts.Where(m => IsBrowseOnlyPath(m.Item2, browseRoot)).ToList();
            mounts = mounts.Except(expected).ToList();

            if (mounts.Any())
            {
                return new HealthCheck(GetType(),
                    HealthCheckResult.Error,
                    $"{_localizationService.GetLocalizedString("MountSeriesHealthCheckMessage")}{string.Join(", ", mounts.Select(m => $"{m.Item1.Name} ({m.Item2})"))}",
                    "#series-mount-ro");
            }

            if (expected.Any())
            {
                return new HealthCheck(GetType(), HealthCheckResult.Notice, $"Read-only library: {browseRoot}. Existing recordings can be indexed and viewed. Imports, renames and deletes cannot write here; choose a writable destination for new downloads.");
            }

            return new HealthCheck(GetType());
        }
    }
}
