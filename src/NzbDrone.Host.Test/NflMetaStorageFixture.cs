using System;
using System.IO;
using FluentAssertions;
using NUnit.Framework;
using NzbDrone.Common.EnvironmentInfo;

namespace NzbDrone.Host.Test
{
    [TestFixture]
    [NonParallelizable]
    public class NflMetaStorageFixture
    {
        private const string VariableName = "GRIDIRONARR_API_KEY_FILE";
        private string _originalValue;

        [SetUp]
        public void SetUp()
        {
            _originalValue = Environment.GetEnvironmentVariable(VariableName);
            Environment.SetEnvironmentVariable(VariableName, null);
        }

        [TearDown]
        public void TearDown()
        {
            Environment.SetEnvironmentVariable(VariableName, _originalValue);
        }

        [Test]
        public void should_default_api_key_storage_to_the_selected_app_data_folder()
        {
            var appDataFolder = Path.Combine(Path.GetTempPath(), "gridironarr-preview-test");
            var context = new StartupContext($"-data={appDataFolder}");

            var path = Bootstrap.ConfigureNflMetaApiKeyStorage(context);

            path.Should().Be(Path.Combine(appDataFolder, "nflmeta-api-key"));
            Environment.GetEnvironmentVariable(VariableName).Should().Be(path);
        }

        [Test]
        public void should_preserve_explicit_api_key_storage_configuration()
        {
            var configuredPath = Path.Combine(Path.GetTempPath(), "configured-nflmeta-api-key");
            Environment.SetEnvironmentVariable(VariableName, configuredPath);

            var path = Bootstrap.ConfigureNflMetaApiKeyStorage(new StartupContext(Array.Empty<string>()));

            path.Should().Be(configuredPath);
            Environment.GetEnvironmentVariable(VariableName).Should().Be(configuredPath);
        }
    }
}
