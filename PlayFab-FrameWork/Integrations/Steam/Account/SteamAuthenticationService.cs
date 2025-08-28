using PlayFab;
using PlayFab.ClientModels;
using System;
using UnityEngine;
using HeathenEngineering.SteamworksIntegration.API;
using HeathenEngineering.SteamworksIntegration;
using System.Threading.Tasks;
using AEB.PlayFab.Players;
using PlayFab.SharedModels;
using AEB.PlayFab.Automation;
using System.Collections.Generic;
using Steamworks;
using System.Linq;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Authentication provider for Steam platform using Heathen Engineering's Steamworks Integration API.
    /// </summary>
    public class SteamAuthenticationService : IAuthenticationService
    {
        #region Fields

        /// <summary>
        /// Indicates whether a sign-in process is currently in progress.
        /// Prevents multiple sign-in attempts at the same time.
        /// </summary>
        public bool IsSigningIn { get; private set; }

        /// <summary>
        /// Current ticket.
        /// </summary>
        AuthenticationTicket currentTicket = null;

        #endregion

        #region Events

        /// <summary>
        /// Occurs when the sign-in process completes successfully.
        /// Provides the result of the sign-in operation.
        /// </summary>
        public event Action<LoginResult> OnSignInSuccess;

        /// <summary>
        /// Occurs when the sign-in process fails.
        /// Provides details about the sign-in failure.
        /// </summary>
        public event Action<PlayFabError> OnSignInFailed;

        /// <summary>
        /// Occurs when the user signs out successfully.
        /// </summary>
        public event Action OnSignOut;

        /// <summary>
        /// Occurs when linking any account succeeds.
        /// Provides the result of the link operation.
        /// </summary>
        public event Action<PlayFabResultCommon> OnLinkSuccess;

        /// <summary>
        /// Occurs when linking any account fails.
        /// Provides details about the link failure.
        /// </summary>
        public event Action<PlayFabError> OnLinkFailed;

        /// <summary>
        /// Occurs when all steps of autantication finishes.
        /// </summary>
        public event Action OnFinalized;


        #endregion

        #region Public

        /// <summary>
        /// Initiates the sign-in process using Steam authentication.
        /// </summary>
        public async void SignIn()
        {
            if (IsSigningIn)
            {
                Debug.LogWarning("[SteamAuthenticationProvider] Sign-in is already in progress.");
                return;
            }

            if (!App.Initialized)
            {
                Debug.LogError("[SteamAuthenticationProvider] Steam API is not initialized.");
                OnSignInFailed?.Invoke(new PlayFabError { ErrorMessage = "Steam API is not initialized." });
                return;
            }

            IsSigningIn = true;
            Debug.Log("[SteamAuthenticationProvider] Attempting to sign in with Steam...");

            currentTicket = await RequestNewAuthTicket();

            if (!currentTicket.Verified)
            {
                string errorMessage = "[SteamAuthenticationProvider] Steam authentication ticket is not verified.";
                Debug.LogError(errorMessage);
                OnSignInFailed?.Invoke(new PlayFabError { ErrorMessage = errorMessage });
                return;
            }

            PlayFabLogin(AccountManager.TITLE_ID);
        }


        /// <summary>
        /// Signs the user out by clearing PlayFab credentials and logging out from Steam.
        /// </summary>
        public void SignOut()
        {
            OnSignOut?.Invoke();
            PlayFabClientAPI.ForgetAllCredentials();

            if (App.Initialized)
            {
                Authentication.CancelAllTickets();
                Authentication.EndAllSessions();
            }

            currentTicket = null;
        }

        #endregion

        #region Private

        /// <summary>
        /// Requests a new Steam authentication ticket asynchronously.
        /// </summary>
        async Task<AuthenticationTicket> RequestNewAuthTicket()
        {
            // Use TaskCompletionSource to await the result of the callback-based API
            var tcs = new TaskCompletionSource<AuthenticationTicket>();

            // Request a new authentication ticket
            Authentication.GetAuthSessionTicket(UserData.Me, (ticket, ioError) =>
            {
                if (ioError || ticket == null || !Authentication.IsAuthTicketValid(ticket))
                {
                    tcs.SetException(new Exception("Failed to retrieve Steam authentication ticket."));
                    return;
                }

                tcs.SetResult(ticket);
            });

            var newTicket = await tcs.Task;
            return newTicket;
        }


        /// <summary>
        /// Uses the provided Steam authentication ticket to authenticate with PlayFab.
        /// </summary>
        /// <param name="ticket">The Steam authentication ticket to use.</param>
        /// <param name="titleId">The PlayFab title ID.</param>
        /// <param name="createAccount">Whether to create a PlayFab account if one does not exist.</param>
        void PlayFabLogin(string titleId, bool createAccount = true)
        {
            var request = new LoginWithCustomIDRequest
            {
                CustomId = UserData.Me.SteamId.ToString() + "1",
                CreateAccount = createAccount,
                TitleId = titleId,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetUserAccountInfo = true,
                    GetPlayerProfile = true,
                    GetUserReadOnlyData = true
                }
            };

            PlayFabClientAPI.LoginWithCustomID(request, OnPlayFabLoginSuccess, OnPlayFabLoginFailure);
        }

        /// <summary>
        /// Links a Steam ID to the currently logged-in PlayFab account.
        /// </summary>
        /// <param name="steamID">The Steam ID to link with the PlayFab account.</param>
        /// <returns>
        /// A Task that represents the asynchronous operation. The task result is true if linking succeeded; 
        /// otherwise, an exception is thrown.
        /// </returns>
        Task LinkSteamIDToPlayFabAsync(string steamID)
        {
            var tcs = new TaskCompletionSource<bool>();

            if (!PlayFabClientAPI.IsClientLoggedIn())
            {
                tcs.SetException(new Exception("User must be logged in to PlayFab before linking Steam ID."));
                return tcs.Task;
            }

            if (string.IsNullOrEmpty(steamID))
            {
                tcs.SetException(new Exception("Steam ID is null or empty. Cannot link to PlayFab account."));
                return tcs.Task;
            }

            PlayFabClientAPI.AddGenericID(new AddGenericIDRequest
            {
                GenericId = new GenericServiceId
                {
                    ServiceName = ServiceTypeUtility.GetServiceName(ServiceType.Steam),
                    UserId = steamID
                }
            },
            result =>
            {
                Debug.Log("[SteamAuthenticationService] Successfully linked Steam ID to PlayFab account.");
                OnLinkSuccess?.Invoke(result);
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"[SteamAuthenticationService] Error linking Steam ID: {error.GenerateErrorReport()}");
                OnLinkFailed?.Invoke(error);
                tcs.SetException(new Exception($"Error linking Steam ID: {error.ErrorMessage}"));
            });

            return tcs.Task;
        }

        /// <summary>
        /// Fetches the user's Steam friends and adds them to the PlayFab friend list using a Cloud Script function.
        /// </summary>
        /// <returns>
        /// A Task that represents the asynchronous operation. Logs success or failure messages to the console.
        /// </returns>
        async Task FetchSteamFriendsAsync()
        {
            var steamFriends = await GetSteamFriendsAsync();

            List<object> friendIds = new List<object>();

            foreach (var friend in steamFriends)
                friendIds.Add(new { id = friend.FriendId.ToString(), type = ServiceTypeUtility.GetServiceName(ServiceType.Steam) });

            if (friendIds.Count > 0)
            {
                var parameter = new { ids = friendIds };
                var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.ADD_FRIENDS_FROM_IDS, parameter);

                if (result)
                    Debug.Log("[SteamAuthenticationService] Successfully added Steam friends in PlayFab.");
                else
                    Debug.LogWarning("[SteamAuthenticationService] Failed to add some or all Steam friends in PlayFab.");
            }
            else
                Debug.Log("[SteamAuthenticationService] No Steam friends to add.");
        }

        /// <summary>
        /// Asynchronously retrieves the logged-in user's Steam friends.
        /// </summary>
        /// <returns>A list of Steam friends.</returns>
        Task<List<UserData>> GetSteamFriendsAsync()
        {
            var tcs = new TaskCompletionSource<List<UserData>>();
            List<UserData> allFriends = Friends.Client.GetFriends(EFriendFlags.k_EFriendFlagImmediate).ToList();
            allFriends.RemoveAll(f => f == UserData.Me);
            tcs.SetResult(allFriends);
            return tcs.Task;
        }

        /// <summary>
        /// Callback invoked upon a successful PlayFab login.
        /// </summary>
        /// <param name="result">The result returned by PlayFab upon successful login.</param>
        async void OnPlayFabLoginSuccess(LoginResult result)
        {
            bool hasGenericId = await PlayerData.EnsureGenericId(result);

            if (!hasGenericId)
            {
                Debug.LogWarning($"[SteamAuthenticationProvider] No Generic ID : {result.PlayFabId}");
                return;
            }

            if (result.NewlyCreated)
            {
                await LinkSteamIDToPlayFabAsync(UserData.Me.FriendId.ToString());
                await FetchSteamFriendsAsync();
            }
               

            IsSigningIn = false;
            OnSignInSuccess?.Invoke(result);
            OnFinalized?.Invoke();
        }

        /// <summary>
        /// Callback invoked when PlayFab login fails.
        /// </summary>
        /// <param name="error">The error returned by PlayFab.</param>
        void OnPlayFabLoginFailure(PlayFabError error)
        {
            string detailedErrorMessage = $"[SteamAuthenticationProvider] PlayFab login failed.\n" +
                                    $"Error Code: {error.Error}\n" +
                                    $"Error Message: {error.ErrorMessage}\n" +
                                    $"HTTP Code: {error.HttpCode}\n" +
                                    $"HTTP Status: {error.HttpStatus}\n" +
                                    $"Custom Data: {error.CustomData}\n";

            Debug.LogError(detailedErrorMessage);

            if (currentTicket != null)
            {
                Authentication.CancelAuthTicket(currentTicket);
                currentTicket = null;
            }

            IsSigningIn = false;
            OnSignInFailed?.Invoke(error);
            OnLinkFailed?.Invoke(error);
        }

        #endregion
    }
}
