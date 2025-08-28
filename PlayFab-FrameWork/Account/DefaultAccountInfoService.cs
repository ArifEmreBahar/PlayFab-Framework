using PlayFab.ClientModels;
using AEB.PlayFab.Base;
using AEB.PlayFab.Players;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Default provider for account information using PlayFab.
    /// </summary>
    public class DefaultAccountInfoService : IAccountInfoService
    {
        /// <summary>
        /// Initializes and fetches account information from PlayFab.
        /// Sets the online status to true and updates the last login time to the current time.
        /// Also updates these values on PlayFab side.
        /// </summary>
        /// <param name="onComplete">Callback invoked with the retrieved account information.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public async void InitializeAccountInfo(LoginResult result, Action<Account> onComplete)
        {
            try
            {
                string genericId = result.InfoResultPayload?.UserReadOnlyData[ServiceTypeUtility.GetServiceName(ServiceType.AEB)].Value;
                string avatarUrl = result.InfoResultPayload?.AccountInfo?.TitleInfo?.AvatarUrl;
                Sprite avatar = await Loader.LoadSprite(avatarUrl);
                string level = await GetUserLevelAsync();
                DateTime currentTime = DateTime.UtcNow;
                PlayFab.Base.Status status = PlayFab.Base.Status.Online;
                string username = result.InfoResultPayload?.AccountInfo?.TitleInfo?.DisplayName;

                Credential credential = new Credential(result.PlayFabId, genericId, result.SessionTicket, result.EntityToken.Entity.Id, AccountManager.Platform);
                Profile profile = new Profile(new Base.Avatar(avatarUrl, avatar), username, level, status, currentTime);

                onComplete?.Invoke(new Account(profile, credential));
            }
            catch (Exception ex)
            {
                Debug.LogError($"Exception in InitializeAccountInfoAsync: {ex.Message}");
                onComplete?.Invoke(null);
            }
        }

        /// <summary>
        /// Retrieves the user's level from PlayFab.
        /// </summary>
        /// <returns>The user's level as a string. Returns "0" if not found or on error.</returns>
        async Task<string> GetUserLevelAsync()
        {
            string level = "0";

            try
            {
                await PlayerData.GetUserData(PlayerData.Keys.LEVEL, (key, data) =>
                {
                    if (!string.IsNullOrEmpty(data))
                        level = data;
                    else
                        Debug.LogWarning("User level not found. Defaulting to '0'.");
                });
            }
            catch (Exception ex)
            {
                Debug.LogError($"Error retrieving user level: {ex.Message}");
            }

            return level;
        }
    }
}
