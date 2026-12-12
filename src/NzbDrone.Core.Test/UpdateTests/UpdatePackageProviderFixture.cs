using System;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Test.Framework;
using NzbDrone.Core.Update;

namespace NzbDrone.Core.Test.UpdateTests
{
    public class UpdatePackageProviderFixture : CoreTest<UpdatePackageProvider>
    {
        [TestCase("main")]
        [TestCase("develop")]
        [TestCase("gridironarr")]
        public void should_never_offer_upstream_packages(string branch)
        {
            var version = new Version(0, 1);
            Subject.GetLatestUpdate(branch, version).Should().BeNull();
            Subject.GetRecentUpdates(branch, version, null).Should().BeEmpty();
        }
    }
}
