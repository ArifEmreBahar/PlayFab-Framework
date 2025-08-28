using AEB.PlayFab.Base;
using UnityEngine;
using UnityEngine.Events;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Manages events related to account operations in PlayFab.
    /// </summary>
    public class AccountManagerUnityEvents : MonoBehaviour
    {
        #region Events

        /// <summary>
        /// Event triggered when sign-in is successful.
        /// </summary>
        public UnityEvent<string> OnSignInSuccess;

        /// <summary>
        /// Event triggered when already signed in.
        /// </summary>
        public UnityEvent<string> OnAlreadySignedIn;

        /// <summary>
        /// Event triggered when profile initialized.
        /// </summary>
        public UnityEvent<Account> OnProfileInitialized;

        /// <summary>
        /// Event triggered when the profile has already been initialized.
        /// </summary>
        public UnityEvent<Account> OnAlreadyProfileInitialized;

        #endregion

        #region Unity

        /// <summary>
        /// Subscribes to the account manager events.
        /// </summary>
        void OnEnable()
        {
            AccountManager.Events.Credential.OnSignInSuccess += HandleSignInSuccess;
            AccountManager.Events.Credential.OnAlreadySignedIn += HandleAlreadySignedIn;
            AccountManager.Events.Profile.OnProfileInitialized += HandleProfileInitialization;
            AccountManager.Events.Profile.OnAlreadyProfileInitialized += HandleAlreadyProfileInitialized;
        }

        /// <summary>
        /// Unsubscribes from the account manager events.
        /// </summary>
        void OnDisable()
        {
            AccountManager.Events.Credential.OnSignInSuccess -= HandleSignInSuccess;
            AccountManager.Events.Credential.OnAlreadySignedIn -= HandleAlreadySignedIn;
            AccountManager.Events.Profile.OnProfileInitialized -= HandleProfileInitialization;
            AccountManager.Events.Profile.OnAlreadyProfileInitialized -= HandleAlreadyProfileInitialized;
        }

        #endregion

        #region Handlers

        /// <summary>
        /// Handles the sign-in success event.
        /// </summary>
        /// <param name="account">The signed-in account.</param>
        void HandleSignInSuccess(Account account)
        {
            OnSignInSuccess?.Invoke(AccountManager.Account.Credential.PlayfabID);
        }

        /// <summary>
        /// Handles the already signed-in event.
        /// </summary>
        /// <param name="account">The already signed-in account.</param>
        void HandleAlreadySignedIn(Account account)
        {
            OnAlreadySignedIn?.Invoke(AccountManager.Account.Credential.PlayfabID);
        }

        /// <summary>
        /// Handles the profile initialization event.
        /// </summary>
        /// <param name="account">The account whose profile was initialized.</param>
        void HandleProfileInitialization(Account account)
        {
            OnProfileInitialized?.Invoke(account);
        }

        /// <summary>
        /// Handles the already profile initialized event.
        /// </summary>
        /// <param name="account">The account whose profile was already initialized.</param>
        void HandleAlreadyProfileInitialized(Account account)
        {
            OnAlreadyProfileInitialized?.Invoke(account);
        }

        #endregion
    }
}