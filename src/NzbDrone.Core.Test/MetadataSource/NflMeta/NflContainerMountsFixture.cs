using System.Linq;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.MetadataSource.NflMeta;

namespace NzbDrone.Core.Test.MetadataSource.NflMeta
{
    [TestFixture]
    public class NflContainerMountsFixture
    {
        // Trimmed from the gridironarr-ga container on Unraid.
        private static readonly string[] MountInfo =
        {
            "1788 694 0:47 /btrfs/subvolumes/x / rw,noatime - btrfs /dev/loop2 rw",
            "1790 1788 0:401 / /proc rw,nosuid,nodev,noexec,relatime - proc proc rw",
            "1791 1788 0:402 / /dev rw,nosuid - tmpfs tmpfs rw",
            "1793 1788 0:404 / /sys ro,nosuid,nodev,noexec,relatime - sysfs sysfs ro",
            "1797 1788 0:42 /appdata/gridironarr-ga /config rw,noatime - btrfs /dev/nvme2n1p1 rw",
            "1798 1788 0:42 /gridironarr-ga/downloads /downloads rw,noatime - btrfs /dev/nvme2n1p1 rw",
            "1799 1788 0:42 /gridironarr-ga/library /library rw,noatime - btrfs /dev/nvme2n1p1 rw",
            "1800 1788 0:47 /containers/c/hostname /etc/hostname rw,noatime - btrfs /dev/loop2 rw",
            "1803 1788 0:42 /sab-staging/complete/gridironarr-ga /staging/complete/gridironarr-ga rw,noatime - btrfs /dev/nvme2n1p1 rw",
            "1810 1788 0:42 /user/TV\\040Shows/NFL /TV\\040Shows ro,noatime - shfs shfs rw",
            "1684 1790 0:401 /bus /proc/bus ro,nosuid - proc proc rw"
        };

        [Test]
        public void lists_only_owner_mounted_folders()
        {
            NflContainerMounts.Parse(MountInfo, "/config").Select(m => m.Path).Should()
                .Equal("/TV Shows", "/downloads", "/library", "/staging/complete/gridironarr-ga");
        }

        [Test]
        public void reports_read_only_mounts()
        {
            NflContainerMounts.Parse(MountInfo, "/config").Single(m => m.Path == "/TV Shows").ReadOnly.Should().BeTrue();
            NflContainerMounts.Parse(MountInfo, "/config").Single(m => m.Path == "/library").ReadOnly.Should().BeFalse();
        }

        [Test]
        public void app_data_is_never_offered()
        {
            NflContainerMounts.Parse(MountInfo, "/config/").Should().NotContain(m => m.Path.StartsWith("/config"));
        }
    }
}
