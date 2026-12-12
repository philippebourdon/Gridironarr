using System;
using System.Collections.Generic;

namespace NzbDrone.Core.Update
{
    public interface IUpdatePackageProvider
    {
        UpdatePackage GetLatestUpdate(string branch, Version currentVersion);
        List<UpdatePackage> GetRecentUpdates(string branch, Version currentVersion, Version previousVersion = null);
    }

    public class UpdatePackageProvider : IUpdatePackageProvider
    {
        // A Sonarr package would replace this fork. All installations use
        // external updates until Gridironarr publishes its own verified feed.
        public UpdatePackage GetLatestUpdate(string branch, Version currentVersion) => null;

        public List<UpdatePackage> GetRecentUpdates(string branch, Version currentVersion, Version previousVersion) => new List<UpdatePackage>();
    }
}
