using PlayFab;
using PlayFab.ClientModels;
using UnityEngine;
using System.Linq;
using System;
using AEB.PlayFab.Players;
using PlayFab.SharedModels;

namespace AEB.PlayFab.Authorization
{
    public class DefaultAuthenticationService : IAuthenticationService
    {
        #region Events 

        /// <summary>
        /// Triggered when the user successfully signs in.
        /// </summary>
        public event Action<LoginResult> OnSignInSuccess;

        /// <summary>
        /// Triggered when the user's sign-in attempt fails.
        /// </summary>
        public event Action<PlayFabError> OnSignInFailed;

        /// <summary>
        /// Triggered when the user signs out.
        /// </summary>
        public event Action OnSignOut;

        /// <summary>
        /// Triggered when linking a custom ID to the user's account succeeds.
        /// </summary>
        public event Action<PlayFabResultCommon> OnLinkSuccess;

        /// <summary>
        /// Triggered when linking a custom ID to the user's account fails.
        /// </summary>
        public event Action<PlayFabError> OnLinkFailed;

        /// <summary>
        /// Triggered when all account-related processes have been finalized.
        /// </summary>
        public event Action OnFinalized;

        #endregion

        #region Public 

        /// <summary>
        /// Initiates the sign-in process using the device ID.
        /// </summary>
        public void SignIn()
        {
            string deviceId = GetDeviceId();

            var request = new LoginWithCustomIDRequest
            {
                CustomId = deviceId,
                CreateAccount = true,
                TitleId = AccountManager.TITLE_ID,
                InfoRequestParameters = new GetPlayerCombinedInfoRequestParams
                {
                    GetUserAccountInfo = true,
                    GetPlayerProfile = true,
                    GetUserReadOnlyData = true
                }
            };

            PlayFabClientAPI.LoginWithCustomID(request, OnLoginSuccess, OnLoginFailure);
        }

        /// <summary>
        /// Signs the user out by clearing PlayFab credentials.
        /// </summary>
        public void SignOut()
        {
            OnSignOut?.Invoke();
        }

        #endregion

        #region Private 

        /// <summary>
        /// Handles successful login callbacks.
        /// </summary>
        /// <param name="result">The result from PlayFab.</param>
        async void OnLoginSuccess(LoginResult result)
        {
            bool hasGenericId = await PlayerData.EnsureGenericId(result);

            if (!hasGenericId)
            {
                Debug.LogWarning($"[DefaultAuthenticationProvider] No Generic ID : {result.PlayFabId}");
                return;
            }

            result.InfoResultPayload.AccountInfo.TitleInfo.DisplayName = result.PlayFabId;
            OnSignInSuccess?.Invoke(result);
            OnFinalized?.Invoke();
        }

        /// <summary>
        /// Handles failed login callbacks.
        /// </summary>
        /// <param name="error">The error returned by PlayFab.</param>
        void OnLoginFailure(PlayFabError error)
        {
            string errorMessage = string.Join(" ", error.ErrorDetails.Values.SelectMany(list => list));

            Debug.LogError($"[DefaultAuthenticationProvider] Unsuccessful login: {error.ErrorMessage}");

            OnSignInFailed?.Invoke(error);
        }

        /// <summary>
        /// Retrieves the device ID based on the current platform.
        /// </summary>
        /// <returns>A string representing the device ID.</returns>
        string GetDeviceId()
        {
            string deviceId = SystemInfo.deviceUniqueIdentifier; // Fallback for unsupported platforms
#if UNITY_EDITOR
            // If on a non-supported platform or if platform-specific ID retrieval failed, use the fallback
            if (string.IsNullOrEmpty(deviceId))
                Debug.Log($"[DefaultAuthenticationProvider] Using Custom Device ID: {deviceId}");
#elif UNITY_ANDROID
            try
            {
                // Retrieve Android device ID using Android Java classes
                AndroidJavaClass clsUnity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                AndroidJavaObject objActivity = clsUnity.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaObject objResolver = objActivity.Call<AndroidJavaObject>("getContentResolver");
                AndroidJavaClass clsSecure = new AndroidJavaClass("android.provider.Settings$Secure");
                string android_id = clsSecure.CallStatic<string>("getString", objResolver, "android_id");

                if (!string.IsNullOrEmpty(android_id))
                {
                    deviceId = android_id;
                    Debug.Log($"[DefaultAuthenticationProvider] Using Android Device ID: {android_id}");
                }
                else
                {
                    Debug.Log("[DefaultAuthenticationProvider] Failed to retrieve Android Device ID. Using fallback deviceUniqueIdentifier.");
                }
            }
            catch (Exception e)
            {
                // Log any exceptions encountered during device ID retrieval
                Debug.LogError($"[DefaultAuthenticationProvider] Error retrieving Android Device ID: {e.Message}. Using fallback deviceUniqueIdentifier.");
            }
#elif UNITY_IOS
            // Retrieve iOS device ID
            string ios_id = UnityEngine.iOS.Device.vendorIdentifier;
            if (!string.IsNullOrEmpty(ios_id))
            {
                deviceId = ios_id;
                Debug.Log($"[DefaultAuthenticationProvider] Using iOS Device ID: {ios_id}");
            }
            else
            {
                Debug.Log("[DefaultAuthenticationProvider] Failed to retrieve iOS Device ID. Using fallback deviceUniqueIdentifier.");
            }
#endif
            return deviceId;
        }

        #endregion
    }
}