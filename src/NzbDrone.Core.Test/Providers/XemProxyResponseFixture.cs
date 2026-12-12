using System.Collections.Generic;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Common.Http;
using NzbDrone.Core.DataAugmentation.Xem;
using NzbDrone.Core.DataAugmentation.Xem.Model;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Providers
{
    [TestFixture]
    public class XemProxyResponseFixture : CoreTest<XemProxy>
    {
        private void GivenResponse<T>(string path, string json)
        {
            Mocker.GetMock<IHttpClient>()
                  .Setup(c => c.Get<XemResult<List<T>>>(It.Is<HttpRequest>(r => r.Url.ToString() == "https://thexem.info/map/" + path)))
                  .Returns<HttpRequest>(r => new HttpResponse<XemResult<List<T>>>(new HttpResponse(r, new HttpHeader(), json)));
        }

        [Test]
        public void should_only_return_positive_series_ids()
        {
            GivenResponse<string>("havemap?origin=tvdb", """{"result":"success","data":["73141","invalid","0","-1","82807"]}""");

            Subject.GetXemSeriesIds().Should().Equal(73141, 82807);
        }

        [TestCase(12345, "no show with the tvdb_id")]
        [TestCase(279042, "no single connection")]
        public void should_return_empty_when_known_error(int id, string message)
        {
            GivenResponse<XemSceneTvdbMapping>($"all?id={id}&origin=tvdb", $$"""{"result":"failure","message":"{{message}}","data":[]}""");

            Subject.GetSceneTvdbMappings(id).Should().BeEmpty();
        }

        [Test]
        public void should_only_return_episodes_with_scene_mappings()
        {
            GivenResponse<XemSceneTvdbMapping>("all?id=78916&origin=tvdb", """
                {"result":"success","data":[
                    {"tvdb":{"season":1,"episode":1}},
                    {"tvdb":{"season":1,"episode":2},"scene":{"season":2,"episode":1}}
                ]}
                """);

            var mapping = Subject.GetSceneTvdbMappings(78916).Should().ContainSingle().Which;
            mapping.Tvdb.Episode.Should().Be(2);
            mapping.Scene.Season.Should().Be(2);
            mapping.Scene.Episode.Should().Be(1);
        }
    }
}
