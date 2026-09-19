using FluentAssertions;
using FluentValidation;
using NUnit.Framework;
using NzbDrone.Core.Validation;

namespace NzbDrone.Core.Test.ValidationTests
{
    [TestFixture]
    public class AppNameValidatorFixture
    {
        private readonly AppNameValidator _validator = new AppNameValidator();

        [TestCase("Gridironarr")]
        [TestCase("Gridironarr Preview")]
        [TestCase("My Gridironarr")]
        [TestCase("gridironarr")]
        public void should_accept_gridironarr_instance_names(string instanceName)
        {
            _validator.Validate(new TestResource { InstanceName = instanceName }).IsValid.Should().BeTrue();
        }

        [TestCase("")]
        [TestCase("Preview")]
        [TestCase("Sonarr")]
        public void should_reject_non_gridironarr_instance_names(string instanceName)
        {
            _validator.Validate(new TestResource { InstanceName = instanceName }).IsValid.Should().BeFalse();
        }

        private class AppNameValidator : AbstractValidator<TestResource>
        {
            public AppNameValidator()
            {
                RuleFor(resource => resource.InstanceName).StartsOrEndsWithAppName();
            }
        }

        private class TestResource
        {
            public string InstanceName { get; set; }
        }
    }
}
