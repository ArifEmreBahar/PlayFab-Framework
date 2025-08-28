using System;
using System.Threading.Tasks;
using UnityEngine;
using HeathenEngineering.SteamworksIntegration.API;
using HeathenEngineering.SteamworksIntegration;
using AEB.PlayFab.Players;
using PlayFab.ClientModels;
using AEB.PlayFab.Base;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Provides account information from the Steam platform using Heathen Engineering's Steamworks Integration API.
    /// </summary>
    public class SteamAccountInfoService : IAccountInfoService
    {
        #region Public

        /// <summary>
        /// Initializes and fetches account information from Steam.
        /// </summary>
        /// <param name="onComplete">Callback invoked with the retrieved account information.</param>
        public async void InitializeAccountInfo(LoginResult result, Action<Account> onComplete)
        {
            if (!App.Initialized)
            {
                Debug.LogError("[SteamAccountInfoProvider] Steam API is NOT initialized.");
                onComplete?.Invoke(default);
                return;
            }

            string genericId = result.InfoResultPayload?.UserReadOnlyData[PlayerData.Keys.GENERIC_ID].Value;
            string avatarUrl = await PlayerData.GetSteamAvatarUrl(UserData.Me.SteamId.ToString()); //result.InfoResultPayload?.AccountInfo?.TitleInfo?.AvatarUrl;
            Texture2D avatarTx = await GetSteamAvatar(UserData.Me);
            Sprite avatar = SpriteFromTexture(avatarTx); //await Loader.LoadSprite(avatarUrl);
            string level = await FetchLevel();
            DateTime currentTime = DateTime.UtcNow;
            PlayFab.Base.Status status = PlayFab.Base.Status.Online;
            string username = GetSteamUsername(UserData.Me); //result.InfoResultPayload?.AccountInfo?.TitleInfo?.DisplayName;

            Credential credential = new Credential(result.PlayFabId, genericId, result.SessionTicket, result.EntityToken.Entity.Id, AccountManager.Platform);
            Profile profile = new Profile(new Base.Avatar(avatarUrl, avatar), username, level, status, currentTime);

            onComplete?.Invoke(new Account(profile, credential));

        }

        #endregion

        #region Private

        /// <summary>
        /// Retrieves the Steam user's display name using Heathen's API.
        /// </summary>
        /// <returns>The Steam user's display name.</returns>
        string GetSteamUsername(UserData user)
        {
            if (user != null)
                return user.Name;

            Debug.LogWarning("[SteamAccountInfoProvider] Unable to retrieve Steam username.");
            return "Unknown User";
        }

        /// <summary>
        /// Asynchronously retrieves the Steam avatar for the specified user.
        /// </summary>
        /// <param name="user">The UserData object representing the Steam user.</param>
        /// <returns>A Task that represents the asynchronous operation. The task result contains the user's avatar as a Texture2D.</returns>
        Task<Texture2D> GetSteamAvatar(UserData user)
        {
            if (user == null)
                throw new ArgumentNullException(nameof(user));

            // If the avatar is already loaded, return it immediately.
            if (user.Avatar != null)
                return Task.FromResult(user.Avatar);

            // Create a TaskCompletionSource to handle the asynchronous callback.
            var tcs = new TaskCompletionSource<Texture2D>();

            // Load the avatar and set the result when done.
            user.LoadAvatar(result =>
            {
                if (result != null)
                {
                    tcs.SetResult(result);
                }
                else
                {
                    tcs.SetException(new Exception("Failed to load avatar."));
                }
            });

            return tcs.Task;
        }

        /// <summary>
        /// Asynchronously fetches the user's level from PlayFab.
        /// </summary>
        /// <returns>The user's level as a string.</returns>
        async Task<string> FetchLevel()
        {
            string level = "0"; // Default level

            // Awaiting the asynchronous PlayFab data retrieval
            await PlayerData.GetUserData(PlayerData.Keys.LEVEL, (key, data) =>
            {
                if (!string.IsNullOrEmpty(data))
                    level = data;
                else
                    Debug.LogWarning("[SteamAccountInfoProvider] Level data is null or empty.");
            });

            return level;
        }

        /// <summary>
        /// Converts a Texture2D to a Sprite.
        /// </summary>
        /// <param name="texture">The Texture2D to convert.</param>
        /// <returns>A Sprite created from the texture.</returns>
        Sprite SpriteFromTexture(Texture2D texture)
        {
            if (texture == null)
            {
                Debug.LogError("[SteamAccountInfoProvider] Texture is null. Cannot create Sprite.");
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
        }

        #endregion
    }
}
