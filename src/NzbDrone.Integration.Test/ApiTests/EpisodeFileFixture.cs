using System.Collections.Generic;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Integration.Test.Client;
using Sonarr.Api.V3.EpisodeFiles;

namespace NzbDrone.Integration.Test.ApiTests
{
    [TestFixture]
    public class EpisodeFileFixture : IntegrationTest
    {
        private ClientBase<EpisodeFileResource> _episodeFiles;

        protected override void InitRestClients()
        {
            base.InitRestClients();
            _episodeFiles = new ClientBase<EpisodeFileResource>(RestClient, ApiKey);
        }

        [Test]
        public void should_return_no_episode_files_for_a_new_series()
        {
            var series = EnsureSeries(PrimarySeriesTvdbId, PrimarySeriesTitle);

            var episodeFiles = _episodeFiles.All(new Dictionary<string, object>
            {
                { "seriesId", series.Id }
            });

            episodeFiles.Should().BeEmpty();
        }
    }
}
