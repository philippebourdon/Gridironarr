using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Core.Datastore.Converters;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.Datastore.Converters
{
    [TestFixture]
    public class ProviderSettingConverterFixture : CoreTest<ProviderSettingConverter>
    {
        [TestCase(null)]
        [TestCase("")]
        [TestCase("{}")]
        public void should_defer_parsing_to_provider_repository(object dbValue)
        {
            Subject.Parse(dbValue).Should().BeNull();
        }
    }
}
