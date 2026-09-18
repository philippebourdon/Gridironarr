using System.Net;
using FluentAssertions;
using NUnit.Framework;
using Sonarr.Api.V3.Indexers;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class ReleaseFixture : IntegrationTest
    {
        [Test]
        public void should_reject_release_without_an_indexer()
        {
            var result = Releases.InvalidPost(new ReleaseResource { Guid = "unknown" }, HttpStatusCode.BadRequest);

            result.Should().NotBeNull();
        }
    }
}
