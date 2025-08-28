using System;

namespace AEB.PlayFab.Base
{
    /// <summary>
    /// Represents a user account containing profile and credential information.
    /// </summary>
    public class Account
    {
        /// <summary>
        /// Gets or sets the user's profile information.
        /// </summary>
        public Profile Profile { get; set; }

        /// <summary>
        /// Gets or sets the user's credential information.
        /// </summary>
        public Credential Credential { get; set; }

        /// <summary>
        /// Initializes a new instance of the <see cref="Account"/> class with default values.
        /// </summary>
        public Account()
        {
            Profile = new Profile();
            Credential = new Credential();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Account"/> class with specified profile and credential.
        /// </summary>
        /// <param name="profile">The user's profile information.</param>
        /// <param name="credential">The user's credential information.</param>
        public Account(Profile profile, Credential credential)
        {
            Profile = profile ?? new Profile();
            Credential = credential ?? new Credential();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Account"/> class with a specified profile.
        /// </summary>
        /// <param name="profile">The user's profile information.</param>
        public Account(Profile profile)
        {
            Profile = profile ?? new Profile();
            Credential = new Credential();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Account"/> class with specified credential.
        /// </summary>
        /// <param name="credential">The user's credential information.</param>
        public Account(Credential credential)
        {
            Profile = new Profile();
            Credential = credential ?? new Credential();
        }

        /// <summary>
        /// Initializes a new instance of the <see cref="Account"/> class by copying another account.
        /// </summary>
        /// <param name="other">The account to copy.</param>
        public Account(Account other)
        {
            if (other == null)
            {
                throw new ArgumentNullException(nameof(other), "Account to copy cannot be null.");
            }

            Profile = other.Profile != null ? new Profile
            (
                other.Profile.Avatar,
                other.Profile.UserName,
                other.Profile.Level,
                other.Profile.Status,
                other.Profile.LastLogInTime
            ) : new Profile();

            Credential = other.Credential != null ? new Credential
            (
                other.Credential.PlayfabID,
                other.Credential.GenericID,
                other.Credential.SessionTicket,
                other.Credential.EntityId,
                other.Credential.Platform
            ) : new Credential();
        }

        /// <summary>
        /// Returns a string representation of the Account.
        /// </summary>
        public override string ToString()
        {
            return $"Account Profile: [Username: {Profile?.UserName}, Level: {Profile?.Level}, Status: {Profile?.Status}, Last Login: {Profile?.LastLogInTime}]" +
                   $" | Credentials: [PlayfabID: {Credential?.PlayfabID}, GenericID: {Credential?.GenericID}, SessionTicket: {Credential?.SessionTicket}, EntityId: {Credential?.EntityId}, Platform: {Credential?.Platform}]";
        }
    }
}
