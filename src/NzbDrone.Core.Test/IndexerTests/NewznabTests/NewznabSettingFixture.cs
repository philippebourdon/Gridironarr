using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Indexers.Newznab;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.IndexerTests.NewznabTests
{
    public class NewznabSettingFixture : CoreTest
    {
        [Test]
        public void picked_game_search_is_on_by_default()
        {
            new NewznabSettings().NflBacklog.Should().BeTrue();
        }

        [Test]
        public void saved_opt_out_is_kept()
        {
            var settings = NzbDrone.Common.Serializer.STJson.Deserialize<NewznabSettings>("{\"baseUrl\":\"https://example.org\",\"nflBacklog\":false}");

            settings.NflBacklog.Should().BeFalse();
        }

        [Test]
        public void settings_saved_without_the_field_get_the_default()
        {
            var settings = NzbDrone.Common.Serializer.STJson.Deserialize<NewznabSettings>("{\"baseUrl\":\"https://example.org\"}");

            settings.NflBacklog.Should().BeTrue();
        }

        [TestCase("http://nzbs.org")]
        [TestCase("http:///www.nzbplanet.net")]
        public void requires_apikey(string url)
        {
            var setting = new NewznabSettings()
            {
                ApiKey = "",
                BaseUrl = url
            };

            setting.Validate().IsValid.Should().BeFalse();
            setting.Validate().Errors.Should().Contain(c => c.PropertyName == nameof(NewznabSettings.ApiKey));
        }

        [TestCase("")]
        [TestCase("  ")]
        [TestCase(null)]
        public void invalid_url_should_not_apikey(string url)
        {
            var setting = new NewznabSettings
            {
                ApiKey = "",
                BaseUrl = url
            };

            setting.Validate().IsValid.Should().BeFalse();
            setting.Validate().Errors.Should().NotContain(c => c.PropertyName == nameof(NewznabSettings.ApiKey));
            setting.Validate().Errors.Should().Contain(c => c.PropertyName == nameof(NewznabSettings.BaseUrl));
        }

        [TestCase("http://nzbs2.org")]
        public void doesnt_requires_apikey(string url)
        {
            var setting = new NewznabSettings()
            {
                ApiKey = "",
                BaseUrl = url
            };

            setting.Validate().IsValid.Should().BeTrue();
        }
    }
}
