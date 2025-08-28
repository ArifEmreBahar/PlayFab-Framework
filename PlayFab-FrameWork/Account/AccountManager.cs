using PlayFab;
using PlayFab.ClientModels;
using AEB.PlayFab.Base;
using AEB.PlayFab.Friend;
using AEB.PlayFab.Players;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Manages user accounts and profiles using the PlayFab service. Handles sign-in, sign-out, and retrieval of account information.
    /// </summary>
    public static class AccountManager
    {
        /// <summary>
        /// The PlayFab title ID associated with the application.
        /// </summary>
        public static readonly string TITLE_ID = "9D78D";

        #region Fields

        /// <summary>
        /// Indicates whether Initialized.
        /// </summary>
        public static bool Initialized { get; private set; }

        /// <summary>
        /// Indicates whether a user is currently signed in.
        /// </summary>
        public static bool IsSignedIn => Account.Credential != null && !string.IsNullOrEmpty(Account.Credential.PlayfabID);

        /// <summary>
        /// Indicates whether a user is currently exists.
        /// </summary>
        public static bool IsProfileExists => Account.Profile != null && !string.IsNullOrEmpty(Account.Profile.UserName);

        /// <summary>
        /// Gets the current user account information.
        /// </summary>
        public static Account Account { get; private set; } = new Account();

        /// <summary>
        /// Gets the event manager responsible for handling account and profile events.
        /// </summary>
        public static AccountManagerEvents Events { get; private set; } = new AccountManagerEvents();

        /// <summary>
        /// Gets the current platform the game is running on.
        /// </summary>
        public static Platform Platform { get; private set; }

        /// <summary>
        /// The authentication service used to manage sign-in and sign-out processes.
        /// </summary>
        static IAuthenticationService authService;

        /// <summary>
        /// The account info service used to retrieve and display account information.
        /// </summary>
        static IAccountInfoService accountInfoService;

        #endregion

        #region Events

        /// <summary>
        /// Event triggered for logging purposes.
        /// </summary>
        /// <param name="message">The log message.</param>
        public static event Action<string> OnLog;

        #endregion

        #region Public

        /// <summary>
        /// Initializes the AccountManager with a specific authentication provider.
        /// </summary>
        /// <param name="platform">An implementation of <see cref="IAuthenticationService"/>.</param>
        public static void Initialize()
        {
            Platform = GetPlatform();

            var factory = new ServiceFactory();

            authService = factory.CreateAuthenticationService();
            accountInfoService = factory.CreateAccountInfoService();

            authService.OnSignInSuccess += HandleSignInSuccess;
            authService.OnFinalized += HandleFinalized;
            authService.OnSignInFailed += HandleSignInFailed;
            authService.OnSignOut += HandleSignOut;

            Initialized = true;
        }

        /// <summary>
        /// Initiates the sign-in process using the configured authentication provider.
        /// </summary>
        public static void SignIn()
        {
            if (IsProfileExists)
            {
                Log($"Profile already exists as {Account.Profile?.UserName}");
                Events.Profile.InvokeAlreadyProfileInitialized(Account);
            }

            if (IsSignedIn)
            {
                Log($"Already signed in as {Account.Credential?.PlayfabID}");
                Events.Credential.InvokeAlreadySignedIn(Account);
                return;
            }

            authService?.SignIn();
        }

        /// <summary>
        /// Initiates the sign-out process using the configured authentication provider.
        /// </summary>
        public static void SignOut()
        {
            Log("Signed out successfully.");
            authService?.SignOut();
        }

        /// <summary>
        /// Cleans up event subscriptions and resets the authentication provider.
        /// </summary>
        public static void Cleanup()
        {
            if (authService != null)
            {
                authService.OnSignInSuccess -= HandleSignInSuccess;
                authService.OnSignInFailed -= HandleSignInFailed;
                authService.OnSignOut -= HandleSignOut;
                authService = null;
            }

            accountInfoService = null;
            Account = new();
            PlayFabClientAPI.ForgetAllCredentials();
            Initialized = false;
        }

        #endregion

        #region Private

        /// <summary>
        /// Updates the player's status when signing in. 
        /// This method sets multiple player data fields including their online status, 
        /// last login time, and platform information. The data is set with public permission.
        /// </summary>
        /// <returns>Returns a boolean indicating whether the update was successful or not.</returns>
        static void UpdateStatusSignIn()
        {
            // TODO :Code serverside handle and make as single call from here !

            _ = PlayerData.SetUserData(PlayerData.Keys.STATUS, Account.Profile.Status.ToString(), permission: UserDataPermission.Public);

            _ = PlayerData.SetUserData(PlayerData.Keys.LAST_LOGIN_TIME, Account.Profile.LastLogInTime?.ToString("o"), permission: UserDataPermission.Public);

            _ = PlayerData.SetUserData(PlayerData.Keys.PLATFORM, Account.Credential.Platform.ToString(), permission: UserDataPermission.Public);

            _ = PlayerData.SetUserTitleDisplayName(Account.Profile.UserName);

            _ = PlayerData.SetAvatarImageUrl(Account.Profile.Avatar.Link);
        }

        /// <summary>
        /// Updates the player's status when signing out.
        /// This method only updates the player's online status in the player data, 
        /// setting it with public permission.
        /// </summary>
        /// <returns>Returns a boolean indicating whether the update was successful or not.</returns>
        static void UpdateStatusSignOut()
        {
            // TODO :Code serverside handle and make as single call from here !

            var setUserDataTask = PlayerData.SetUserData(PlayerData.Keys.STATUS, Account.Profile.Status.ToString(), permission: UserDataPermission.Public);
            var resetGameRequestsTask = Friends.ResetGameRequests(Account.Credential.PlayfabID);

            if (Task.WhenAny(setUserDataTask, resetGameRequestsTask).Wait(TimeSpan.FromSeconds(2)))
                Log($"UpdateStatusSignOut : Tasks completed within timeout");
            else
                Log($"UpdateStatusSignOut : Timeout occurred, proceed with closing");
        }

        /// <summary>
        /// Handles successful sign-in event by setting up the account and profile information.
        /// </summary>
        /// <param name="result">The result of the sign-in operation containing user account details.</param>
        static void HandleSignInSuccess(LoginResult result)
        {
            Action handleFinalization = null;

            handleFinalization = () =>
            {
                // NOTE: IMPORTANT!!! 
                // Since all operations after this point are based on the PlayFabID, 
                // we assign it before completing the account initialization process.
                Account.Credential.PlayfabID = result.PlayFabId;

                accountInfoService?.InitializeAccountInfo(result, (account) =>
                {
                    Account = account;
                    Events.Profile.InvokeProfileInitialized(Account);

                    UpdateStatusSignIn();
                });

                authService.OnFinalized -= handleFinalization;
            };

            authService.OnFinalized += handleFinalization;         
        }

        static void HandleFinalized() { }

        /// <summary>
        /// Handles failed sign-in event and logs the error message.
        /// </summary>
        /// <param name="error">The error returned from the sign-in attempt.</param>
        static void HandleSignInFailed(PlayFabError error)
        {
            Log($"Sign-in failed: {error}");
            Events.Credential.InvokeSignInFailed(error.ErrorMessage);
        }

        /// <summary>
        /// Handles the logic for signing out the current user, 
        /// including updating their status and invoking the sign-out event.
        /// </summary>
        static void HandleSignOut()
        {
            Log("Sign-out was successful.");

            Events.Credential.InvokeSignOut(Account);
            Account.Profile.Status = Status.Offline;
            UpdateStatusSignOut();
        }

        /// <summary>
        /// Logs a message and triggers the <see cref="OnLog"/> event if subscribed.
        /// </summary>
        /// <param name="message">The log message to be recorded.</param>
        static void Log(string message)
        {
            //Debug.Log($"[AccountManager] {message}");
            OnLog?.Invoke(message);
        }

        /// <summary>
        /// Gets the platform the game is currently running on.
        /// </summary>
        /// <returns>The detected platform as a `Platform` enum.</returns>
        static Platform GetPlatform()
        {
            Platform platform = Platform.Default;
#if         UNITY_EDITOR

#elif       UNITY_STANDALONE_WIN
            platform = Platform.Steam;
#elif       UNITY_ANDROID
            platform = Platform.Oculus;
#endif
            return platform;
        }

        #endregion
    }
}