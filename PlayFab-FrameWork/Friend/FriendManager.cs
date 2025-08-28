using AEB.PlayFab.Authorization;
using AEB.PlayFab.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AEB.PlayFab.Friend
{
    public static class FriendManager
    {
        #region Fields

        static PlatformFriendService _friendService;

        /// <summary>
        /// Indicates whether Initialized.
        /// </summary>
        public static bool Initialized { get; private set; }

        #endregion

        #region Events

        /// <summary>
        /// Event triggered when the friend service has completed its initialization process.
        /// </summary>
        public static event Action OnInitialized;

        /// <summary>
        /// Event triggered when the friend list is updated.
        /// </summary>
        public static event Action<List<Account>> OnFriendListChanged;

        /// <summary>
        /// Event triggered when the friend request list is updated.
        /// </summary>
        public static event Action<List<Account>> OnFriendRequestListChanged;

        #endregion

        #region Public

        /// <summary>
        /// Initializes the Friend Service Manager and the underlying DefaultFriendService.
        /// </summary>
        public static void Initialize()
        {
            if (Initialized)
            {
                Debug.LogWarning("[FriendManager] FriendServiceManager is already initialized.");
                return;
            }

            if(!AccountManager.IsSignedIn || !AccountManager.IsProfileExists)
            {
                Debug.LogWarning("[FriendManager] Account is not initialized.");
                return;
            }

            _friendService = new ServiceFactory().CreateAuthenticationService(AccountManager.Account.Credential.PlayfabID);

            _friendService.OnFriendListUpdated += HandleFriendListUpdated;
            _friendService.OnFriendRequestListUpdated += HandleFriendRequestListUpdated;
            _friendService.Initialize(() =>
            {
                Initialized = true;
                OnInitialized?.Invoke();
                Debug.Log("[FriendManager] FriendServiceManager initialized.");
            });
        }

        /// <summary>
        /// Partially updates the friend and request caches. 
        /// </summary>
        public static void Fetch(Action onComplete = null) {

            _friendService.Fetch(() => onComplete?.Invoke());
        }

        /// <summary>
        /// Adds a friend by their PlayFab ID.
        /// </summary>
        /// <param name="playFabId">The PlayFab ID of the friend to add.</param>
        public static void AddFriend(string playFabId)
        {
            if (!IsInitialized()) return;

            _friendService.AddFriend(playFabId);
        }

        /// <summary>
        /// Removes a friend by their PlayFab ID.
        /// </summary>
        /// <param name="playFabId">The PlayFab ID of the friend to remove.</param>
        public static void RemoveFriend(string playFabId)
        {
            if (!IsInitialized()) return;

            _friendService.RemoveFriend(playFabId);
        }

        /// <summary>
        /// Retrieves the list of all friends from the cache.
        /// </summary>
        /// <returns>A list of all friends as Account objects, or null if the service is not initialized.</returns>
        public static List<Account> GetFriends()
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache;
        }

        /// <summary>
        /// Retrieves a specific friend by their PlayFabId from the cache.
        /// </summary>
        /// <param name="playfabId">The PlayFabId of the friend to retrieve.</param>
        /// <returns>The Account object of the specified friend, or null if not found or the service is not initialized.</returns>
        public static Account GetFriend(string playfabId)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache.FirstOrDefault(friend => friend.Credential.PlayfabID == playfabId);
        }

        /// <summary>
        /// Retrieves the online status of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend whose status is to be retrieved.</param>
        /// <returns>The Status of the specified friend, or null if not found or the service is not initialized.</returns>
        public static Status? GetStatus(string friendPlayFabId)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache.FirstOrDefault(friend => friend.Credential.PlayfabID == friendPlayFabId)?.Profile.Status;
        }

        /// <summary>
        /// Retrieves the online statuses of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIds representing the friends whose statuses are to be retrieved.</param>
        /// <returns>A dictionary where each key is a PlayFabId and each value is the corresponding friend's Status, or null if the service is not initialized.</returns>
        public static Dictionary<string, Status?> GetStatuses(List<string> friendPlayFabIds)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache
                   .Where(friend => friendPlayFabIds.Contains(friend.Credential.PlayfabID))
                   .ToDictionary(friend => friend.Credential.PlayfabID, friend => friend.Profile.Status);
        }

        /// <summary>

        /// <summary>
        /// Retrieves the last login time of a specified friend based on their PlayFabID.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabID of the friend.</param>
        /// <returns>
        /// The last login time as a DateTime, or null if the friend is not found or the service is uninitialized.
        /// </returns>
        public static DateTime? GetFriendLastLoginTime(string friendPlayFabId)
        {
            if (!IsInitialized()) return null;

            var friend = _friendService.FriendsCache
                        .FirstOrDefault(f => f.Credential.PlayfabID == friendPlayFabId);

            return friend?.Profile.LastLogInTime;
        }

        /// <summary>
        /// Retrieves the last login times for multiple friends based on a list of their PlayFabIDs.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIDs for the friends.</param>
        /// <returns>
        /// A dictionary with PlayFabIDs as keys and their corresponding last login times as values, 
        /// or null if the service is uninitialized.
        /// </returns>
        public static Dictionary<string, DateTime?> GetFriendsLastLoginTime(List<string> friendPlayFabIds)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache
                   .Where(f => friendPlayFabIds.Contains(f.Credential.PlayfabID))
                   .ToDictionary(f => f.Credential.PlayfabID, f => f.Profile.LastLogInTime);
        }

        /// <summary>
        /// Retrieves the platform of a specified friend based on their PlayFabID.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabID of the friend.</param>
        /// <returns>
        /// The platform of the friend as a Platform enum, or null if the friend is not found or the service is uninitialized.
        /// </returns>
        public static Platform? GetFriendPlatform(string friendPlayFabId)
        {
            if (!IsInitialized()) return null;

            var friend = _friendService.FriendsCache
                        .FirstOrDefault(f => f.Credential.PlayfabID == friendPlayFabId);

            return friend?.Credential.Platform;
        }

        /// <summary>
        /// Retrieves the platforms for multiple friends based on a list of their PlayFabIDs.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIDs for the friends.</param>
        /// <returns>
        /// A dictionary with PlayFabIDs as keys and their corresponding platforms as values, 
        /// or null if the service is uninitialized.
        /// </returns>
        public static Dictionary<string, Platform?> GetFriendsPlatform(List<string> friendPlayFabIds)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache
                   .Where(f => friendPlayFabIds.Contains(f.Credential.PlayfabID))
                   .ToDictionary(f => f.Credential.PlayfabID, f => f.Credential.Platform);
        }

        /// <summary>
        /// Retrieves the level of a specified friend based on their PlayFabID.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabID of the friend whose level is to be retrieved.</param>
        /// <returns>
        /// The level of the specified friend as a string, or null if the friend is not found or the service is uninitialized.
        /// </returns>
        public static string GetFriendLevel(string friendPlayFabId)
        {
            if (!IsInitialized()) return null;

            var friend = _friendService.FriendsCache
                         .FirstOrDefault(f => f.Credential.PlayfabID == friendPlayFabId);

            return friend?.Profile.Level;
        }

        /// <summary>
        /// Retrieves the levels of multiple friends based on a list of their PlayFabIDs.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIDs for the friends whose levels are to be retrieved.</param>
        /// <returns>
        /// A dictionary with PlayFabIDs as keys and corresponding levels as values, 
        /// or null if the service is uninitialized.
        /// </returns>
        public static Dictionary<string, string> GetFriendsLevel(List<string> friendPlayFabIds)
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendsCache
                   .Where(f => friendPlayFabIds.Contains(f.Credential.PlayfabID))
                   .ToDictionary(f => f.Credential.PlayfabID, f => f.Profile.Level);
        }

        /// <summary>
        /// Sends a friend request to the specified target player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabID of the player to send a friend request to.</param>
        public static void AddFriendRequest(string targetPlayerId)
        {
            if (!IsInitialized()) return;

            _friendService.AddFriendRequest(targetPlayerId);
        }

        /// <summary>
        /// Removes a friend request for the specified target player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabID of the player to remove the friend request for.</param>
        public static void RemoveFriendRequest(string targetPlayerId)
        {
            if (!IsInitialized()) return;

            _friendService.RemoveFriendRequest(targetPlayerId);
        }

        /// <summary>
        /// Retrieves the list of friend requests.
        /// </summary>
        /// <returns>
        /// A list of <see cref="Account"/> objects representing friend requests, 
        /// or <c>null</c> if the service is not initialized.
        /// </returns>
        public static List<Account> GetFriendRequests()
        {
            if (!IsInitialized()) return null;

            return _friendService.FriendRequestsCache;
        }

        /// <summary>
        /// Sends a game request to the specified target player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabID of the player to send a game request to.</param>
        public static void AddGameRequest(string targetPlayerId)
        {
            if (!IsInitialized()) return;

            _friendService.AddGameRequest(targetPlayerId);
        }

        /// <summary>
        /// Removes a game request for the specified target player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabID of the player to remove the game request for.</param>
        public static void RemoveGameRequest(string targetPlayerId, Action<Account> onComplete = null)
        {
            if (!IsInitialized()) return;

            _friendService.RemoveGameRequest(targetPlayerId, onComplete);
        }

        /// <summary>
        /// Retrieves the list of game requests.
        /// </summary>
        /// <returns>
        /// A list of <see cref="Account"/> objects representing game requests, 
        /// or <c>null</c> if the service is not initialized.
        /// </returns>
        public static List<Account> GetGameRequests()
        {
            if (!IsInitialized()) return null;

            return _friendService.GameRequestsCache;
        }

        /// <summary>
        /// Retrieves a friend's account information using a generic ID.
        /// </summary>
        /// <param name="genericId">The generic ID of the friend to retrieve.</param>
        /// <param name="onComplete">Callback invoked with the retrieved <see cref="Account"/> information.</param>
        public static void GetFriendByGenericID(string genericId, Action<Account> onComplete)
        {
            if (!IsInitialized()) return;

            _friendService.GetFriendByGenericID(genericId, onComplete);
        }

        #endregion

        #region Private

        /// <summary>
        /// Handles the event when the friend list is updated.
        /// </summary>
        /// <param name="updatedFriends">The updated list of friends.</param>
        static void HandleFriendListUpdated(List<Account> updatedFriends)
        {
            OnFriendListChanged?.Invoke(updatedFriends);
        }

        static void HandleFriendRequestListUpdated(List<Account> updatedFriends)
        {
            OnFriendRequestListChanged?.Invoke(updatedFriends);
        }
        
        /// <summary>
        /// Checks if the FriendServiceManager is initialized. Logs an error if not initialized and returns false.
        /// </summary>
        /// <returns>Returns true if initialized; otherwise, false.</returns>
        static bool IsInitialized()
        {
            if (!Initialized)
            {
                Debug.LogError("[FriendManager] FriendServiceManager is not initialized.");
                return false;
            }

            return true;
        }

        #endregion
    }
}
