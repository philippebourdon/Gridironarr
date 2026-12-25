using System;

namespace NzbDrone.Core.Authentication
{
    public enum OwnerSetupResult
    {
        Created,
        AlreadyExists,
        NotLocal,
        MissingUsername,
        PasswordTooShort,
        PasswordMismatch
    }

    public interface IOwnerSetupService
    {
        bool NeedsOwner();
        OwnerSetupResult CreateOwner(string username, string password, string confirmPassword, bool fromLocalNetwork, out User user);
    }

    // A fresh install has no account. The first visitor on the local network
    // chooses the username and password; nothing is generated or written to disk.
    public class OwnerSetupService : IOwnerSetupService
    {
        public const int MinimumPasswordLength = 8;
        private static readonly object Gate = new object();

        private readonly IUserService _users;

        public OwnerSetupService(IUserService users)
        {
            _users = users;
        }

        public bool NeedsOwner() => _users.FindUser() == null;

        public OwnerSetupResult CreateOwner(string username, string password, string confirmPassword, bool fromLocalNetwork, out User user)
        {
            user = null;

            lock (Gate)
            {
                if (!NeedsOwner())
                {
                    return OwnerSetupResult.AlreadyExists;
                }

                if (!fromLocalNetwork)
                {
                    return OwnerSetupResult.NotLocal;
                }

                if (string.IsNullOrWhiteSpace(username))
                {
                    return OwnerSetupResult.MissingUsername;
                }

                if (password == null || password.Length < MinimumPasswordLength)
                {
                    return OwnerSetupResult.PasswordTooShort;
                }

                if (!string.Equals(password, confirmPassword, StringComparison.Ordinal))
                {
                    return OwnerSetupResult.PasswordMismatch;
                }

                user = _users.Add(username.Trim(), password);
                return OwnerSetupResult.Created;
            }
        }
    }
}
