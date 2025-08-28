using AEB.PlayFab.Base;
using System;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Class responsible for managing account-related events and profile-related events.
    /// </summary>
    public class AccountManagerEvents
    {
        /// <summary>
        /// Gets the instance of <see cref="CredentialEvents"/> responsible for handling account-related events.
        /// </summary>
        public CredentialEvents Credential { get; private set; } = new CredentialEvents();

        /// <summary>
        /// Gets the instance of <see cref="ProfileEvents"/> responsible for handling profile-related events.
        /// </summary>
        public ProfileEvents Profile { get; private set; } = new ProfileEvents();

        /// <summary>
        /// Contains events related to account operations such as sign-in, sign-out, and failure handling.
        /// </summary>
        public class CredentialEvents
        {
            /// <summary>
            /// Event triggered upon a successful sign-in.
            /// </summary>
            public event Action<Account> OnSignInSuccess;

            /// <summary>
            /// Event triggered when an attempt to sign in while already signed in.
            /// </summary>
            public event Action<Account> OnAlreadySignedIn;

            /// <summary>
            /// Event triggered when a sign-in attempt fails.
            /// </summary>
            /// <param name="errorMessage">The error message describing the failure.</param>
            public event Action<string> OnSignInFailed;

            /// <summary>
            /// Event that is triggered when a player signs out. 
            /// This event provides the player's credential information to subscribers.
            /// </summary>
            public event Action<Account> OnSignOut;

            /// <summary>
            /// Invokes the OnSignInSuccess event.
            /// </summary>
            internal void InvokeSignInSuccess(Account credential)
            {
                OnSignInSuccess?.Invoke(credential);
            }

            /// <summary>
            /// Invokes the OnAlreadySignedIn event.
            /// </summary>
            internal void InvokeAlreadySignedIn(Account credential)
            {
                OnAlreadySignedIn?.Invoke(credential);
            }

            /// <summary>
            /// Invokes the OnSignInFailed event.
            /// </summary>
            /// <param name="errorMessage">The error message to pass to the event handlers.</param>
            internal void InvokeSignInFailed(string errorMessage)
            {
                OnSignInFailed?.Invoke(errorMessage);
            }

            /// <summary>
            /// Invokes the OnSignOut event, passing the player's credential information to all event subscribers.
            /// </summary>
            /// <param name="credential">The credential information of the player who is signing out.</param>
            internal void InvokeSignOut(Account credential)
            {
                OnSignOut?.Invoke(credential);
            }
        }

        /// <summary>
        /// Contains events related to profile operations such as profile initialization and updates.
        /// </summary>
        public class ProfileEvents
        {
            /// <summary>
            /// Event triggered upon a successful profile initializaton.
            /// </summary>
            public event Action<Account> OnProfileInitialized;

            /// <summary>
            /// Event triggered when an attempt to sign in while already profile initialized.
            /// </summary>
            public event Action<Account> OnAlreadyProfileInitialized;

            /// <summary>
            /// Invokes the OnProfileInitialized event.
            /// </summary>
            internal void InvokeProfileInitialized(Account profile)
            {
                OnProfileInitialized?.Invoke(profile);
            }

            /// <summary>
            /// Invokes the OnProfileInitialized event.
            /// </summary>
            internal void InvokeAlreadyProfileInitialized(Account profile)
            {
                OnAlreadyProfileInitialized?.Invoke(profile);
            }
        }
    }
}