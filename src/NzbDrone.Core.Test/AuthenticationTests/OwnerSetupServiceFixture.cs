using System;
using FluentAssertions;
using Moq;
using NUnit.Framework;
using NzbDrone.Core.Authentication;
using NzbDrone.Core.Test.Framework;

namespace NzbDrone.Core.Test.AuthenticationTests
{
    [TestFixture]
    public class OwnerSetupServiceFixture : CoreTest<OwnerSetupService>
    {
        private User _existing;

        [SetUp]
        public void Setup()
        {
            _existing = null;
            Mocker.GetMock<IUserService>().Setup(u => u.FindUser()).Returns(() => _existing);
            Mocker.GetMock<IUserService>()
                  .Setup(u => u.Add(It.IsAny<string>(), It.IsAny<string>()))
                  .Returns((string name, string _) => _existing = new User { Username = name.ToLowerInvariant(), Identifier = Guid.NewGuid() });
        }

        [Test]
        public void fresh_install_needs_an_owner()
        {
            Subject.NeedsOwner().Should().BeTrue();
        }

        [Test]
        public void creates_the_owner_with_the_chosen_password()
        {
            Subject.CreateOwner(" phil ", "correct horse", "correct horse", true, out var user).Should().Be(OwnerSetupResult.Created);

            user.Username.Should().Be("phil");
            Mocker.GetMock<IUserService>().Verify(u => u.Add("phil", "correct horse"), Times.Once());
            Subject.NeedsOwner().Should().BeFalse();
        }

        [Test]
        public void a_second_owner_cannot_be_created()
        {
            Subject.CreateOwner("phil", "correct horse", "correct horse", true, out _);

            Subject.CreateOwner("other", "another pass", "another pass", true, out var user).Should().Be(OwnerSetupResult.AlreadyExists);
            user.Should().BeNull();
            Mocker.GetMock<IUserService>().Verify(u => u.Add("other", It.IsAny<string>()), Times.Never());
        }

        [Test]
        public void the_owner_cannot_be_claimed_from_outside_the_local_network()
        {
            Subject.CreateOwner("phil", "correct horse", "correct horse", false, out _).Should().Be(OwnerSetupResult.NotLocal);
            Subject.NeedsOwner().Should().BeTrue();
        }

        [TestCase("", "longenough", "longenough", OwnerSetupResult.MissingUsername)]
        [TestCase("phil", "short", "short", OwnerSetupResult.PasswordTooShort)]
        [TestCase("phil", "longenough", "different1", OwnerSetupResult.PasswordMismatch)]
        public void invalid_choices_are_rejected(string username, string password, string confirm, OwnerSetupResult expected)
        {
            Subject.CreateOwner(username, password, confirm, true, out _).Should().Be(expected);
            Mocker.GetMock<IUserService>().Verify(u => u.Add(It.IsAny<string>(), It.IsAny<string>()), Times.Never());
        }
    }
}
