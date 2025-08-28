using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using AEB.PlayFab.Authorization;
using AEB.PlayFab.Automation;
using AEB.PlayFab.Base;

namespace AEB.PlayFab.Players
{
    /// <summary>
    /// Manages player data operations such as retrieving, setting, and deleting user data in PlayFab.
    /// </summary>
    public static class PlayerData
    {
        #region Events

        /// <summary>
        /// Event triggered for logging messages.
        /// </summary>
        public static event Action<string> onLog;

        /// <summary>
        /// Event triggered when user data is retrieved. Provides the key and data as parameters.
        /// </summary>
        public static event Action<string, string> onUserDataRetrieved;

        #endregion

        #region Keys

        /// <summary>
        /// Contains keys for player data fields.
        /// </summary>
        public static class Keys
        {

            public const string LEVEL = "level";
            public const string LAST_PLAYED_LEVEL = "lastPlayedLevel";
            public const string SIZE = "size";
            public const string COLOR = "color";
            public const string STATUS = "status";
            public const string LAST_LOGIN_TIME = "lastLoginTime";
            public const string PLATFORM = "platform";
            public const string FRIEND_REQUESTS = "friendRequests";
            public const string GAME_REQUESTS = "gameRequests";
            public const string CURRENT_ROOM = "currentRoom";
            public const string GENERIC_ID = "AEBService";

            public const string TURN_STYLE = "turnStyle";
            public const string TURN_SMOOTH_SPEED = "turnSmoothSpeed";
            public const string TURN_SNAP_ANGLE = "turnSnapAngle"; 
            public const string MOVEMENT_SPEED = "movementSpeed";

            public const string MUSIC_VOLUME = "musicVolume";
            public const string SFX_VOLUME = "sfxVolume";
            public const string UI_VOLUME = "uiVolume";
            public const string VOICE_VOLUME = "voiceVolume";
        }

        #endregion

        #region Public

        /// <summary>
        /// Retrieves user data for a specific key.
        /// </summary>
        /// <param name="key">The key of the data to retrieve.</param>
        /// <param name="getData">Action to execute with the retrieved data.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> GetUserData(string key, Action<string, string> getData)
        {
            var tcs = new TaskCompletionSource<bool>();

            await GetUserData(AccountManager.Account.Credential.PlayfabID, key, (key, data) =>
            {
                getData?.Invoke(key, data);
                tcs.SetResult(true);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves user data for a specific key asynchronously using the provided user ID.
        /// </summary>
        /// <param name="userID">The PlayFab user ID for which to retrieve data.</param>
        /// <param name="key">The key of the data to retrieve.</param>
        /// <param name="getData">An action to execute with the retrieved data. The action takes two string parameters: the key and the corresponding data.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> GetUserData(string userID, string key, Action<string, string> getData)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.GetUserData(new GetUserDataRequest()
            {
                PlayFabId = userID,
                Keys = new List<string>() { key }
            }, result =>
            {

                onLog?.Invoke("User data retrieved successfully");
                string data = result.Data.ContainsKey(key) ? result.Data[key].Value : null;
                onUserDataRetrieved?.Invoke(key, data);
                getData?.Invoke(key, data);
                tcs.SetResult(true);

            }, error =>
            {
                onLog?.Invoke($"Could not retrieve user data | {error.ErrorMessage}");
                getData?.Invoke(key, null);
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves user read-only data for a specific key.
        /// </summary>
        /// <param name="key">The key of the read-only data to retrieve.</param>
        /// <param name="getData">Action to execute with the retrieved data.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> GetUserReadOnlyData(string key, Action<string, string> getData)
        {
            var tcs = new TaskCompletionSource<bool>();

            await GetUserReadOnlyData(AccountManager.Account.Credential.PlayfabID, key, (key, data) =>
            {
                getData?.Invoke(key, data);
                tcs.SetResult(true);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves user read-only data for a specific key asynchronously using the provided user ID.
        /// </summary>
        /// <param name="userID">The PlayFab user ID for which to retrieve read-only data.</param>
        /// <param name="key">The key of the read-only data to retrieve.</param>
        /// <param name="getData">An action to execute with the retrieved data. The action takes two string parameters: the key and the corresponding data.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> GetUserReadOnlyData(string userID, string key, Action<string, string> getData)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.GetUserReadOnlyData(new GetUserDataRequest()
            {
                PlayFabId = userID,
                Keys = new List<string>() { key }
            }, result =>
            {
                onLog?.Invoke("User read-only data retrieved successfully");
                string data = result.Data.ContainsKey(key) ? result.Data[key].Value : null;
                onUserDataRetrieved?.Invoke(key, data);
                getData?.Invoke(key, data);
                tcs.SetResult(true);
            }, error =>
            {
                onLog?.Invoke($"Could not retrieve user read-only data | {error.ErrorMessage}");
                getData?.Invoke(key, null);
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Sets or updates user data for a specific key.
        /// </summary>
        /// <param name="key">The key of the data to set or update.</param>
        /// <param name="userData">The data value to set.</param>
        /// <param name="setData">Optional action to execute with the set data.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> SetUserData(string key, string userData, Action<string, string> setData = null, UserDataPermission permission = UserDataPermission.Private)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest()
            {
                Data = new Dictionary<string, string>() { { key, userData } },
                Permission = permission
            }, result =>
            {
                onLog?.Invoke($"{key} successfully updated");
                setData?.Invoke(key, userData);
                tcs.SetResult(true);
            }, error =>
            {
                onLog?.Invoke($"{key} update unsuccessful | {error.ErrorMessage}");
                setData?.Invoke(key, userData);
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Deletes user data for a specific key.
        /// </summary>
        /// <param name="key">The key of the data to delete.</param>
        /// <param name="deletedData">Action to execute after the data is deleted.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public static async Task<bool> DeleteUserData(string key, Action<string> deletedData = null)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.UpdateUserData(new UpdateUserDataRequest()
            {
                Data = new Dictionary<string, string>() { { key, null } }
            }, result =>
            {
                onLog?.Invoke($"{key} successfully deleted");
                deletedData?.Invoke(key);
                tcs.SetResult(true);
            }, error =>
            {
                onLog?.Invoke($"{key} deletion unsuccessful | {error.ErrorMessage}");
                deletedData?.Invoke(key);
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Checks if user data exists for a specific key.
        /// </summary>
        /// <param name="key">The key to check for existence.</param>
        /// <returns>A task that represents the asynchronous operation, with a boolean result indicating the existence of the data.</returns>
        public static async Task<bool> HasUserData(string key)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.GetUserData(new GetUserDataRequest()
            {
                PlayFabId = AccountManager.Account.Credential.PlayfabID,
                Keys = new List<string>() { key }
            }, result =>
            {
                onLog?.Invoke("Has user data retrieved successfully");
                tcs.SetResult(result.Data.ContainsKey(key));

            }, error =>
            {
                onLog?.Invoke($"Could not retrieve has user data request | {error.ErrorMessage}");
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Updates the player's avatar image URL in PlayFab.
        /// </summary>
        /// <param name="avatarUrl">The URL of the avatar image to set.</param>
        /// <param name="avatarUrlData">Optional callback action to handle the avatar URL data.</param>
        /// <returns>Returns <c>true</c> if the avatar URL was successfully updated; otherwise, <c>false</c>.</returns>
        public static async Task<bool> SetAvatarImageUrl(string avatarUrl, Action<string> avatarUrlData = null)
        {
            string emptyData = string.Empty;
            if (string.IsNullOrEmpty(avatarUrl))
            {
                onLog?.Invoke(emptyData);
                avatarUrlData?.Invoke(emptyData);
                return false;
            }

            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.UpdateAvatarUrl(new UpdateAvatarUrlRequest
            {
                ImageUrl = avatarUrl
            },
            result =>
            {
                onLog?.Invoke("Avatar URL successfully updated.");
                avatarUrlData?.Invoke(avatarUrl);
                tcs.SetResult(true);
            },
            error =>
            {
                string errorMessage = $"Failed to update avatar URL: {error.ErrorMessage}";
                avatarUrlData?.Invoke(emptyData);
                onLog?.Invoke(errorMessage);
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the Steam avatar URL for the given Steam ID by executing a cloud script function.
        /// </summary>
        /// <param name="steamID">The Steam ID of the player.</param>
        /// <param name="avatarUrlData">Optional callback action to handle the avatar URL data.</param>
        /// <returns>Returns the avatar URL as a <c>string</c> if successful; otherwise, <c>null</c>.</returns>
        public static async Task<string> GetSteamAvatarUrl(string steamID, Action<string> avatarUrlData = null)
        {
            if (string.IsNullOrEmpty(steamID))
            {
                onLog?.Invoke("Steam ID cannot be null or empty");
                avatarUrlData?.Invoke(null);
                return null;
            }

            try
            {
                var functionParameter = new { steamID = steamID };
                var functionResult = await CloudScript.ExecuteCloudFunction<SetAvatarUrlResult>(CloudScript.GET_STEAM_AVATAR_URL, functionParameter);
                if (functionResult == null)
                {
                    avatarUrlData?.Invoke(null);
                    onLog?.Invoke("Unexpected response from cloud script.");
                    return null;
                }

                avatarUrlData?.Invoke(functionResult.AvatarUrl);

                return functionResult.AvatarUrl;
            }
            catch (Exception ex)
            {
                onLog?.Invoke($"Unexpected error: {ex.Message}");
                avatarUrlData?.Invoke(null);
                return null;
            }
        }

        /// <summary>
        /// Updates the user's display name using the PlayFab API.
        /// </summary>
        /// <param name="name">The new display name for the user.</param>
        /// <param name="displayName">An optional callback to invoke with the provided display name once the operation completes.</param>
        /// <returns>A Task that resolves to <c>true</c> if the operation was successful, or <c>false</c> otherwise.</returns>
        public static async Task<bool> SetUserTitleDisplayName(string name, Action<string> displayName = null)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.UpdateUserTitleDisplayName(new UpdateUserTitleDisplayNameRequest
            {
                DisplayName = name
            },
            result =>
                {
                onLog?.Invoke($"{name} successfully set");
                displayName?.Invoke(name);
                tcs.SetResult(true);
                },
            error =>
                {
                    onLog?.Invoke($"{name} set unsuccessful | {error.ErrorMessage}");
                    displayName?.Invoke(name);
                    tcs.SetResult(false);
                });

            return await tcs.Task;
        }

        /// <summary>
        /// Ensures that the Generic ID (AEBService) is present in the user's read-only data.
        /// This method attempts to retrieve the Generic ID from PlayFab with retries and adds it
        /// to the provided login result's InfoResultPayload if found.
        /// </summary>
        /// <param name="result">The login result containing the InfoResultPayload.</param>
        /// <param name="maxRetries">The maximum number of retry attempts to retrieve the Generic ID.</param>
        /// <param name="delayMilliseconds">The delay in milliseconds between retries.</param>
        /// <returns>
        /// A task that represents the asynchronous operation. Returns <c>true</c> if the Generic ID
        /// was successfully retrieved and added to the InfoResultPayload; otherwise, <c>false</c>.
        /// </returns>
        public async static Task<bool> EnsureGenericId(LoginResult result, int maxRetries = 5, int delayMilliseconds = 1000)
        {
            if (result == null)
                return false;
            string genericId = null;
            for (int i = 0; i < maxRetries; i++)
            {
                bool success = await PlayerData.GetUserReadOnlyData(ServiceTypeUtility.GetServiceName(ServiceType.AEB), (key, val) =>
                {
                    genericId = val;
                });
                if (success && !string.IsNullOrEmpty(genericId))
                {
                    if (!result.InfoResultPayload.UserReadOnlyData.ContainsKey(ServiceTypeUtility.GetServiceName(ServiceType.AEB)))
                    {
                        result.InfoResultPayload.UserReadOnlyData.Add(ServiceTypeUtility.GetServiceName(ServiceType.AEB), new UserDataRecord
                        {
                            Value = genericId
                        });
                    }
                    return true;
                }
                await Task.Delay(delayMilliseconds);
            }
            return false;
        }

        #endregion
    }
}
