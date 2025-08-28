using Oculus.Platform;
using Oculus.Platform.Models;
using PlayFab;
using PlayFab.ClientModels;
using PlayFab.SharedModels;
using AEB.PlayFab.Authorization;
using AEB.PlayFab.Automation;
using AEB.PlayFab.Players;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace AEB.Integration.Authorization
{
    /// <summary>
    /// Authentication provider for Oculus platform using Oculus SDK.
    /// </summary>
    public class OculusAuthenticationService : IAuthenticationService
    {
        #region Fields

        /// <summary>
        /// Indicates whether a sign-in process is currently in progress.
        /// Prevents multiple sign-in attempts at the same time.
        /// </summary>
        public bool IsSigningIn { get; private set; }

        /// <summary>
        /// User of the authenticator Oculus Id.
        /// </summary>
        public User Owner { get; private set; }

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
        /// Triggered when all account-related processes have been finalized.
        /// </summary>
        public event Action OnFinalized;

        #endregion

        #region Public

        /// <summary>
        /// Initiates the sign-in process using Oculus authentication.
        /// </summary>
        public async void SignIn()
        {
            if (IsSigningIn)
            {
                Debug.LogWarning("[OculusAuthenticationService] Sign-in is already in progress.");
                return;
            }

            if (!Oculus.Platform.Core.IsInitialized())
            {
                Debug.LogError("[OculusAuthenticationService] Oculus SDK is not initialized.");
                OnSignInFailed?.Invoke(new PlayFabError { ErrorMessage = "Oculus SDK is not initialized." });
                return;
            }

            IsSigningIn = true;

            Owner = await GetLoggedInOculusUserAsync();
            string OculusID = Owner.ID.ToString();
            var playFabLoginResult = await PlayFabLoginAsync(OculusID, AccountManager.TITLE_ID);

            bool hasGenericId = await PlayerData.EnsureGenericId(playFabLoginResult);

            if (!hasGenericId)
            {
                Debug.LogWarning($"[DefaultAuthenticationProvider] No Generic ID : {playFabLoginResult.PlayFabId}");
                return;
            }

            if (playFabLoginResult.NewlyCreated)
            {
                await LinkOculusIDToPlayFabAsync(OculusID);
                await FetchOculusFriendsAsync();
            }

            IsSigningIn = false;
            OnSignInSuccess?.Invoke(playFabLoginResult);

            OnFinalized?.Invoke();
        }

        /// <summary>
        /// Signs the user out by clearing PlayFab credentials.
        /// </summary>
        public void SignOut()
        {
            PlayFabClientAPI.ForgetAllCredentials();
            Debug.Log("[OculusAuthenticationService] Signed out from PlayFab.");

            OnSignOut?.Invoke();
        }

        #endregion

        #region Private

        /// <summary>
        /// Asynchronously retrieves the logged-in Oculus user.
        /// </summary>
        /// <returns>The logged-in Oculus user.</returns>
        Task<User> GetLoggedInOculusUserAsync()
        {
            var tcs = new TaskCompletionSource<User>();
            Users.GetLoggedInUser().OnComplete(message =>
            {
                if (message.IsError)
                {
                    var error = message.GetError();
                    tcs.SetException(new Exception($"Failed to retrieve Oculus user. Code={error.Code}, Message={error.Message}"));
                }
                else
                {
                    tcs.SetResult(message.Data);
                }
            });
            return tcs.Task;
        }

        /// <summary>
        /// Uses the Oculus ID to authenticate with PlayFab.
        /// Since PlayFab doesn't have direct support for Oculus, we log in using the Custom ID API.
        /// </summary>
        /// <param name="oculusId">The Oculus ID to use for PlayFab login.</param>
        /// <param name="titleId">The PlayFab title ID.</param>
        /// <param name="createAccount">Whether to create a new PlayFab account if one does not exist.</param>
        /// <returns>The result of the PlayFab login.</returns>
        Task<LoginResult> PlayFabLoginAsync(string oculusId, string titleId, bool createAccount = true)
        {
            var tcs = new TaskCompletionSource<LoginResult>();

            var request = new LoginWithCustomIDRequest
            {
                CustomId = oculusId,
                CreateAccount = createAccount,
                TitleId = titleId,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetUserAccountInfo = true,
                    GetPlayerProfile = true,
                    GetUserReadOnlyData = true
                }
            };

            Debug.Log("[OculusAuthenticationService] Sending LoginWithCustomID request to PlayFab...");

            PlayFabClientAPI.LoginWithCustomID(request,
                result => tcs.SetResult(result),
                error => tcs.SetException(new Exception($"PlayFab login failed: {error.GenerateErrorReport()}")));

            return tcs.Task;
        }

        /// <summary>
        /// Asynchronously links the Oculus ID to the currently logged-in PlayFab account.
        /// </summary>
        /// <param name="oculusID">The Oculus ID to link to the PlayFab account.</param>
        Task LinkOculusIDToPlayFabAsync(string oculusID)
        {
            var tcs = new TaskCompletionSource<bool>();

            if (!PlayFabClientAPI.IsClientLoggedIn())
            {
                tcs.SetException(new Exception("User must be logged in to PlayFab before linking Oculus ID."));
                return tcs.Task;
            }

            if (string.IsNullOrEmpty(oculusID))
            {
                tcs.SetException(new Exception("Oculus ID is null or empty. Cannot link to PlayFab account."));
                return tcs.Task;
            }

            PlayFabClientAPI.AddGenericID(new AddGenericIDRequest
            {
                GenericId = new GenericServiceId
                {
                    ServiceName = ServiceTypeUtility.GetServiceName(ServiceType.Oculus),
                    UserId = oculusID
                }
            },
            result =>
            {
                Debug.Log("[OculusAuthenticationService] Successfully linked Oculus ID to PlayFab account.");
                OnLinkSuccess?.Invoke(result);
                tcs.SetResult(true);
            },
            error =>
            {
                Debug.LogError($"[OculusAuthenticationService] Error linking Oculus ID: {error.GenerateErrorReport()}");
                OnLinkFailed?.Invoke(error);
                tcs.SetException(new Exception($"Error linking Oculus ID: {error.ErrorMessage}"));
            });

            return tcs.Task;
        }

        /// <summary>
        /// Fetches the logged-in user's Oculus friends and sends their IDs to a PlayFab CloudScript 
        /// function to add them as friends.
        /// </summary>
        async Task FetchOculusFriendsAsync()
        {
            try
            {
                var oculusFriends = await GetOculusFriendsAsync();

                List<object> friendIds = new List<object>();

                foreach (User friend in oculusFriends)
                    friendIds.Add(new { id = friend.ID.ToString(), type = ServiceTypeUtility.GetServiceName(ServiceType.Oculus) });

                if (friendIds.Count > 0)
                {
                    var parameter = new { ids = friendIds };
                    var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.ADD_FRIENDS_FROM_IDS, parameter);

                    if (result)
                        Debug.Log("[OculusAuthenticationService] Successfully added Oculus friends in PlayFab.");
                    else
                        Debug.LogWarning("[OculusAuthenticationService] Failed to add some or all Oculus friends in PlayFab.");
                }
                else
                    Debug.Log("[OculusAuthenticationService] No Oculus friends to add.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[OculusAuthenticationService] Error fetching Oculus friends: {ex.Message}");
            }
        }

        /// <summary>
        /// Asynchronously retrieves the logged-in user's Oculus friends.
        /// </summary>
        /// <returns>A list of Oculus friends.</returns>
        Task<List<User>> GetOculusFriendsAsync()
        {
            var tcs = new TaskCompletionSource<List<User>>();

            Users.GetLoggedInUserFriends().OnComplete(message =>
            {
                if (message.IsError)
                {
                    var error = message.GetError();
                    tcs.SetException(new Exception($"Error fetching Oculus friends: {error.Message}"));
                }
                else
                {
                    var users = new List<User>(message.Data);
                    tcs.SetResult(users);
                }
            });

            return tcs.Task;
        }

        #endregion
    }
}
