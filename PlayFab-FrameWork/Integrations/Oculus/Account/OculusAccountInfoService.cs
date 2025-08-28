using Oculus.Platform;
using Oculus.Platform.Models;
using PlayFab.ClientModels;
using AEB.PlayFab.Base;
using AEB.PlayFab.Players;
using System;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Provides account information from the Oculus platform.
    /// </summary>
    public class OculusAccountInfoService : IAccountInfoService
    {
        /// <summary>
        /// Initializes and fetches account information from Oculus.
        /// </summary>
        /// <param name="onComplete">Callback invoked with the retrieved account information.</param>
        public async void InitializeAccountInfo(LoginResult result, Action<Account> onComplete)
        {
            if (!Oculus.Platform.Core.IsInitialized())
            {
                Debug.LogError("Oculus SDK is NOT initialized.");
                onComplete?.Invoke(default);
                return;
            }

            Users.GetLoggedInUser().OnComplete(async (Message<User> message) =>
            {
                if (message.IsError)
                {
                    Debug.LogError($"Failed to retrieve Oculus user: {message.GetError().Message}");
                    onComplete?.Invoke(default);
                    return;
                }

                User user = message.Data;

                string genericId = result.InfoResultPayload?.UserReadOnlyData[ServiceTypeUtility.GetServiceName(ServiceType.AEB)].Value;
                string level = await FetchLevelAsync();
                Sprite sprite = await FetchProfilePictureAsync(user.ImageURL);
                DateTime currentTime = DateTime.UtcNow;
                PlayFab.Base.Status status = PlayFab.Base.Status.Online;
                string username = !string.IsNullOrEmpty(user.OculusID) ? user.OculusID : "Unknown User";

                Credential credential = new Credential(result.PlayFabId, genericId, result.SessionTicket, result.EntityToken.Entity.Id, AccountManager.Platform);
                Profile profile = new Profile(new PlayFab.Base.Avatar(user.ImageURL, sprite), username, level, status, currentTime);

                onComplete?.Invoke(new Account(profile, credential));
            });
        }

        /// <summary>
        /// Asynchronously fetches the user's level from PlayFab.
        /// </summary>
        /// <returns>The user's level as a string.</returns>
        async Task<string> FetchLevelAsync()
        {
            string level = "0";

            await PlayerData.GetUserData(PlayerData.Keys.LEVEL, (key, data) =>
            {
                if (!string.IsNullOrEmpty(data))
                    level = data;
                else
                    Debug.LogWarning("Level data is null or empty.");
            });

            return level;
        }

        /// <summary>
        /// Asynchronously fetches the profile picture from a URL and converts it to a Sprite.
        /// </summary>
        /// <param name="url">The URL of the profile picture.</param>
        /// <returns>The profile picture as a Sprite.</returns>
        async Task<Sprite> FetchProfilePictureAsync(string url)
        {
            if (string.IsNullOrEmpty(url))
            {
                Debug.LogWarning("Profile picture URL is null or empty.");
                return null;
            }

            try
            {
                UnityWebRequest uwr = UnityWebRequestTexture.GetTexture(url);
                var operation = uwr.SendWebRequest();

                while (!operation.isDone)
                    await Task.Yield();

                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    Texture2D texture = DownloadHandlerTexture.GetContent(uwr);
                    return SpriteFromTexture(texture);
                }
                else
                {
                    Debug.LogError($"Error loading profile picture: {uwr.error}");
                    return null;
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"Exception while fetching profile picture: {ex.Message}");
                return null;
            }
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
                Debug.LogError("Texture is null. Cannot create Sprite.");
                return null;
            }

            return Sprite.Create(
                texture,
                new Rect(0, 0, texture.width, texture.height),
                new Vector2(0.5f, 0.5f)
            );
        }
    }
}
