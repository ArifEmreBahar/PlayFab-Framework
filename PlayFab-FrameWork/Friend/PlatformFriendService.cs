using PlayFab;
using PlayFab.ClientModels;
using AEB.PlayFab.Authorization;
using AEB.PlayFab.Base;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace AEB.PlayFab.Friend
{
    /// <summary>
    /// Interface to define platform-specific friend service operations. This includes
    /// retrieving, adding, and removing friends, as well as event notifications when 
    /// the friend list is updated.
    /// </summary>
    public class PlatformFriendService
    {
        public PlatformFriendService(string ownerPlayfabId)
        {
            OwnerPlayfabId = ownerPlayfabId;
        }

        #region Fields

        /// <summary>
        /// Cache containing the player's friends.
        /// </summary>
        public List<Account> FriendsCache { get; private set; } = new List<Account>();

        /// <summary>
        /// Cache containing pending friend requests to the player.
        /// </summary>
        public List<Account> FriendRequestsCache { get; private set; } = new List<Account>();

        /// <summary>
        /// Cache containing pending game requests.
        /// </summary>
        public List<Account> GameRequestsCache { get; private set; } = new List<Account>();

        #endregion

        #region Events

        /// <summary>
        /// Event invoked when the friend list is updated.
        /// </summary>
        public event Action<List<Account>> OnFriendListUpdated;

        /// <summary>
        /// Event invoked when the friend request list is updated.
        /// </summary>
        public event Action<List<Account>> OnFriendRequestListUpdated;

        /// <summary>
        /// Event invoked when the game request list is updated.
        /// </summary>
        public event Action<List<Account>> OnGameRequestListUpdated;

        #endregion

        #region Properties

        /// <summary>
        /// Gets the PlayFab ID of the owner.
        /// </summary>
        public string OwnerPlayfabId { get; private set; }

        #endregion

        #region Public

        /// <summary>
        /// Initializes the friend and friend request caches by fetching all friends and friend requests,
        /// converting them to `Account` objects, and then performing a clear and full update of the caches.
        /// This method is intended to be run only once during initialization to ensure that the caches are
        /// completely up-to-date and fully synchronized with the server. Subsequent updates should use `Fetch`
        /// to avoid reloading the entire cache unnecessarily.
        /// </summary>
        public virtual void Initialize(Action onComplete = null)
        {
            List<FriendInfo> allFriendsAndRequests = new List<FriendInfo>();

            GetFriends(onComplete: (friendInfos) =>
            {
                allFriendsAndRequests.AddRange(friendInfos);

                GetFriendRequests(OwnerPlayfabId, (friendRequests) =>
                {
                    allFriendsAndRequests.AddRange(friendRequests);

                    GetGameRequests(OwnerPlayfabId, (gameRequests) => {

                        allFriendsAndRequests.AddRange(gameRequests);

                        allFriendsAndRequests = allFriendsAndRequests
                                                .GroupBy(f => f.FriendPlayFabId)
                                                .Select(g => g.First())
                                                .ToList();

                        ConvertFriendInfoToAccount(allFriendsAndRequests, (accounts) =>
                        {
                            var friendAccounts = accounts.Where(account => friendInfos.Any(friend => friend.FriendPlayFabId == account.Credential.PlayfabID)).ToList();
                            var friendRequestAccounts = accounts.Where(account => friendRequests.Any(request => request.FriendPlayFabId == account.Credential.PlayfabID)).ToList();
                            var gameRequestAccounts = accounts.Where(account => gameRequests.Any(request => request.FriendPlayFabId == account.Credential.PlayfabID)).ToList();

                            FriendsCache.Clear();
                            FriendsCache.AddRange(friendAccounts);
                            OnFriendListUpdated?.Invoke(FriendsCache);

                            FriendRequestsCache.Clear();
                            FriendRequestsCache.AddRange(friendRequestAccounts);
                            OnFriendRequestListUpdated?.Invoke(FriendRequestsCache);

                            GameRequestsCache.Clear();
                            GameRequestsCache.AddRange(gameRequestAccounts);
                            OnGameRequestListUpdated?.Invoke(GameRequestsCache);

                            onComplete?.Invoke();
                        });
                    });
                });
            });
        }

        /// <summary>
        /// Fetches and selectively updates the friend and friend request caches with current `Status`,`LastLoginTime`
        /// like few values and some even for just offline friends only. This method does not replace the entire cache; 
        /// instead, it performs a lightweight update focusing on status-related fields. 
        /// </summary>
        public virtual void Fetch(Action onComplete = null)
        {
            List<FriendInfo> allFriendsAndRequests = new List<FriendInfo>();

            List<FriendInfo> friendInfos = null;
            List<FriendInfo> friendRequests = null;
            List<FriendInfo> gameRequests = null;

            int pendingRequests = 3;
            Action checkAllFetched = () =>
            {
                pendingRequests--;
                if (pendingRequests > 0)
                    return;

                allFriendsAndRequests.AddRange(friendInfos);
                allFriendsAndRequests.AddRange(friendRequests);
                allFriendsAndRequests.AddRange(gameRequests);

                List<FriendInfo> newFriends = friendInfos
                    .Where(friendInfo => !FriendsCache.Any(account => account.Credential.PlayfabID == friendInfo.FriendPlayFabId))
                    .ToList();

                List<FriendInfo> newFriendRequests = friendRequests
                    .Where(friendInfo => !FriendRequestsCache.Any(account => account.Credential.PlayfabID == friendInfo.FriendPlayFabId))
                    .ToList();

                List<FriendInfo> newGameRequests = gameRequests
                    .Where(friendInfo => !GameRequestsCache.Any(account => account.Credential.PlayfabID == friendInfo.FriendPlayFabId))
                    .ToList();

                List<string> friendIds = allFriendsAndRequests.Select(friendInfo => friendInfo.FriendPlayFabId).ToList();
                Dictionary<string, Status?> statuses = null;
                Dictionary<string, DateTime?> lastLoginTimes = null;
                Dictionary<string, string> levels = null;

                GetStatuses(friendIds, (s) =>
                {
                    statuses = s;

                    GetLevels(friendIds, (l) =>
                    {
                        levels = l;

                        var offlineFriendIds = friendIds
                              .Where(friendId => statuses != null && statuses.TryGetValue(friendId, out var status) && status == Status.Offline)
                              .ToList();

                        Action proceed = () =>
                        {
                            UpdateFriendsCacheProperty((account, status) => account.Profile.Status = status, statuses);
                            UpdateFriendsCacheProperty((account, level) => account.Profile.Level = level, levels);
                            UpdateFriendsCacheProperty((account, lastLoginTime) => account.Profile.LastLogInTime = lastLoginTime, lastLoginTimes);

                            UpdateFriendRequestsCacheProperty((account, status) => account.Profile.Status = status, statuses);
                            UpdateFriendRequestsCacheProperty((account, level) => account.Profile.Level = level, levels);
                            UpdateFriendRequestsCacheProperty((account, lastLoginTime) => account.Profile.LastLogInTime = lastLoginTime, lastLoginTimes);

                            UpdateGameRequestsCacheProperty((account, status) => account.Profile.Status = status, statuses);
                            UpdateGameRequestsCacheProperty((account, level) => account.Profile.Level = level, levels);
                            UpdateGameRequestsCacheProperty((account, lastLoginTime) => account.Profile.LastLogInTime = lastLoginTime, lastLoginTimes);

                            ConvertFriendInfoToAccount(newFriends.Concat(newFriendRequests).Concat(newGameRequests).ToList(), (accounts) =>
                            {
                                var friendAccounts = accounts
                                    .Where(account => newFriends.Any(friend => friend.FriendPlayFabId == account.Credential.PlayfabID))
                                    .ToList();
                                var friendRequestAccounts = accounts
                                    .Where(account => newFriendRequests.Any(request => request.FriendPlayFabId == account.Credential.PlayfabID))
                                    .ToList();
                                var gameRequestAccounts = accounts
                                    .Where(account => newGameRequests.Any(request => request.FriendPlayFabId == account.Credential.PlayfabID))
                                    .ToList();

                                FriendsCache.AddRange(friendAccounts);
                                FriendRequestsCache.AddRange(friendRequestAccounts);
                                GameRequestsCache.AddRange(gameRequestAccounts);

                                OnFriendListUpdated?.Invoke(FriendsCache);
                                OnFriendRequestListUpdated?.Invoke(FriendRequestsCache);
                                OnGameRequestListUpdated?.Invoke(GameRequestsCache);

                                onComplete?.Invoke();
                            });
                        };

                        if (offlineFriendIds == null || !offlineFriendIds.Any())
                        {
                            lastLoginTimes = new Dictionary<string, DateTime?>();
                            proceed();
                        }
                        else
                        {
                            GetLastLoginTimes(offlineFriendIds, (lastLogins) =>
                            {
                                lastLoginTimes = lastLogins;
                                proceed();
                            });
                        }
                    });
                });
            };

            GetFriends(onComplete: (fi) =>
            {
                friendInfos = fi;
                checkAllFetched();
            });

            GetFriendRequests(OwnerPlayfabId, (fr) =>
            {
                friendRequests = fr;
                checkAllFetched();
            });

            GetGameRequests(OwnerPlayfabId, (gr) =>
            {
                UnityEngine.Debug.Log("GetUserReadOnlyData OwnerPlayfabId: " + OwnerPlayfabId);
                gameRequests = gr;
                checkAllFetched();
            });
        }

        /// <summary>
        /// Adds a friend by username.
        /// </summary>
        /// <param name="friend">FriendInfo containing at least the PlayFabId or Username.</param>
        public void AddFriend(string friendPlayFabId, Action<Account> onComplete = null)
        {
            if (string.IsNullOrEmpty(friendPlayFabId)) return;

            Action<Account> updateCache = (account) =>
            {
                if (account == null) return;

                FriendsCache.Add(account);
                OnFriendListUpdated?.Invoke(FriendsCache);
            };

            _ = Friends.Add(OwnerPlayfabId, friendPlayFabId, (friendInfo) =>
            {
                _ = Friends.Add(friendPlayFabId, OwnerPlayfabId, (friendInfo) =>
                {
                    RemoveFriendRequest(friendPlayFabId, (account) =>
                    {
                        updateCache(account);
                    });
                });
            });
        }

        /// <summary>
        /// Removes a friend by PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend to remove.</param>
        public virtual void RemoveFriend(string friendPlayFabId, Action<Account> onComplete = null)
        {
            if (IsNullOrEmpty(friendPlayFabId)) return;

            Action<FriendInfo> removeFromCache = (friendInfo) =>
            {
                if (friendInfo == null) return;

                Account friend = FriendsCache.FirstOrDefault((playfabId) => playfabId.Credential.PlayfabID == friendInfo.FriendPlayFabId);
                FriendsCache.Remove(friend);
                OnFriendListUpdated?.Invoke(FriendsCache);
            };

            _ = Friends.Remove(friendPlayFabId, (friendInfo) => removeFromCache?.Invoke(friendInfo));
        }

        /// <summary>
        /// Retrieves the current list of friends.
        /// </summary>
        /// <param name="onComplete">Callback with the list of friends.</param>
        public virtual void GetFriends(ExternalFriendSources? externalSource = ExternalFriendSources.None, Action<List<FriendInfo>> onComplete = null)
        {
            _ = Friends.GetFriendsList(externalPlatformFriends: externalSource, onComplete: (list) => onComplete?.Invoke(list));
        }

        /// <summary>
        /// Retrieves the online status of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback invoked with a boolean value indicating if the friend is online (true) or offline (false).</param>
        public virtual void GetStatus(string friendPlayFabId, Action<Status?> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabId)) return;

            _ = Friends.GetOnlineState(friendPlayFabId, (status) => { onComplete?.Invoke(status); });
        }

        /// <summary>
        /// Retrieves the online statuses of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIds representing the friends.</param>
        /// <param name="onComplete">Callback invoked with a dictionary where the key is the PlayFabId and the value is a boolean indicating if the friend is online (true) or offline (false).</param>
        public virtual void GetStatuses(List<string> friendPlayFabIds, Action<Dictionary<string, Status?>> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabIds)) return;

            _ = Friends.GetOnlineStates(friendPlayFabIds, (states) => onComplete?.Invoke(states));
        }

        /// <summary>
        /// Retrieves the last login time of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback invoked with the last login time as a DateTime? (null if the login time is not available).</param>
        public virtual void GetLastLoginTime(string friendPlayFabId, Action<DateTime?> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabId)) return;

            _ = Friends.GetLastLoginTime(friendPlayFabId, (dateTime) => { onComplete?.Invoke(dateTime); });
        }

        /// <summary>
        /// Retrieves the last login times of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="friendPlayFabIds">A list of PlayFabIds representing the friends.</param>
        /// <param name="onComplete">Callback invoked with a dictionary where the key is the PlayFabId and the value is the last login time as DateTime? (null if the login time is not available).</param>
        public virtual void GetLastLoginTimes(List<string> friendPlayFabIds, Action<Dictionary<string, DateTime?>> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabIds)) return;

            _ = Friends.GetLastLoginTimes(friendPlayFabIds, (times) => { onComplete?.Invoke(times); });
        }

        /// <summary>
        /// Retrieves the platform of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback invoked with the friend's platform.</param>
        public virtual void GetPlatform(string friendPlayFabId, Action<Platform?> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabId)) return;

            _ = Friends.GetPlatform(friendPlayFabId, (platform) => { onComplete?.Invoke(platform); });
        }

        /// <summary>
        /// Retrieves the platforms of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="friendPlayFabIds">List of friends' PlayFabIds.</param>
        /// <param name="onComplete">Callback invoked with the platforms of the friends.</param>
        public virtual void GetPlatforms(List<string> friendPlayFabIds, Action<Dictionary<string, Platform?>> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabIds)) return;

            _ = Friends.GetPlatforms(friendPlayFabIds, (platforms) => { onComplete?.Invoke(platforms); });
        }

        /// <summary>
        /// Retrieves the level of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="friendPlayFabId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback invoked with the friend's level as a string.</param>
        public virtual void GetLevel(string friendPlayFabId, Action<string> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabId)) return;

            _ = Friends.GetLevel(friendPlayFabId, (level) => { onComplete?.Invoke(level); });
        }

        /// <summary>
        /// Retrieves the levels of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="friendPlayFabIds">List of friends' PlayFabIds.</param>
        /// <param name="onComplete">Callback invoked with a dictionary of PlayFabId to level.</param>
        public virtual void GetLevels(List<string> friendPlayFabIds, Action<Dictionary<string, string>> onComplete)
        {
            if (IsNullOrEmpty(friendPlayFabIds)) return;

            _ = Friends.GetLevels(friendPlayFabIds, (levels) => { onComplete?.Invoke(levels); });
        }

        /// <summary>
        /// Loads a list of sprites from the provided URLs and returns them in the same order as the input URLs.
        /// </summary>
        /// <param name="avatarsUrl">A list of URLs for the avatar images to load.</param>
        /// <param name="onComplete">An action that receives the loaded list of sprites once all images are processed.</param>
        public virtual void GetSprites(List<string> avatarsUrl, Action<List<Sprite>> onComplete)
        {
            if (IsNullOrEmpty(avatarsUrl)) { onComplete?.Invoke(null); return; }

            _ = Loader.LoadSprites(avatarsUrl, (avatarsResult) => {

                List<Sprite> avatars = new();

                for (int i = 0; i < avatarsUrl.Count; i++)
                    avatars.Add(avatarsResult[i]);

                onComplete?.Invoke(avatars);
            });
        }

        /// <summary>
        /// Sends a friend request to the specified player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the player to send a friend request to.</param>
        /// <param name="onComplete">Callback invoked upon completion with a success flag and message.</param>
        public virtual void AddFriendRequest(string targetPlayerId, Action<Account> onComplete = null)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;
            if (FriendsCache.Any(friend => friend.Credential.PlayfabID == targetPlayerId)) return;

            Action<FriendInfo> friendRequestAdded = (friendInfo) =>
            {
                if (friendInfo == null) return;

                ConvertFriendInfoToAccount(new List<FriendInfo>() { friendInfo }, (accounts) =>
                {
                    Account friend = accounts.First();
                    onComplete?.Invoke(friend);
                });
            };

            _ = Friends.AddFriendRequest(targetPlayerId, (friendInfo) => friendRequestAdded?.Invoke(friendInfo));
        }

        /// <summary>
        /// Removes a previously sent friend request to the specified player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the player to remove the friend request from.</param>
        /// <param name="onComplete">Callback invoked upon completion with a success flag and message.</param>
        public virtual void RemoveFriendRequest(string targetPlayerId, Action<Account> onComplete = null)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;

            Action<FriendInfo> removeFromCache = (friendInfo) =>
            {
                if (friendInfo == null) return;

                Account friend = FriendRequestsCache.FirstOrDefault((playfabId) => playfabId.Credential.PlayfabID == friendInfo.FriendPlayFabId);
                FriendRequestsCache.Remove(friend);
                onComplete?.Invoke(friend);
                OnFriendRequestListUpdated?.Invoke(FriendRequestsCache);
            };

            _ = Friends.RemoveFriendRequest(targetPlayerId, (friendInfo) => removeFromCache?.Invoke(friendInfo));
        }

        /// <summary>
        /// Retrieves the list of pending friend requests for the specified player and invokes the callback with the result.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the target player.</param>
        /// <param name="onComplete">Callback invoked with a list of friend request PlayFabIds.</param>
        public virtual void GetFriendRequests(string targetPlayerId, Action<List<FriendInfo>> onComplete)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;

            _ = Friends.GetFriendRequests(targetPlayerId, (requests) => { onComplete?.Invoke(requests); });
        }

        /// <summary>
        /// Sends a game request to the specified player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the player to send a game request to.</param>
        /// <param name="onComplete">Callback invoked upon completion with a success flag and message.</param>
        public virtual void AddGameRequest(string targetPlayerId, Action<Account> onComplete = null)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;
            if (GameRequestsCache.Any(request => request.Credential.PlayfabID == targetPlayerId)) return;

            Action<FriendInfo> gameRequestAdded = (gameInfo) =>
            {
                if (gameInfo == null) return;

                ConvertFriendInfoToAccount(new List<FriendInfo>() { gameInfo }, (accounts) =>
                {
                    Account gameRequest = accounts.First();
                    onComplete?.Invoke(gameRequest);
                });
            };

            _ = Friends.AddGameRequest(targetPlayerId, (gameInfo) => gameRequestAdded?.Invoke(gameInfo));
        }

        /// <summary>
        /// Removes a previously sent game request to the specified player.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the player to remove the game request from.</param>
        /// <param name="onComplete">Callback invoked upon completion with a success flag and message.</param>
        public virtual void RemoveGameRequest(string targetPlayerId, Action<Account> onComplete = null)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;

            Action<FriendInfo> removeFromCache = (gameInfo) =>
            {
                if (gameInfo == null) return;

                Account gameRequest = GameRequestsCache.FirstOrDefault((account) => account.Credential.PlayfabID == gameInfo.FriendPlayFabId);
                GameRequestsCache.Remove(gameRequest);
                onComplete?.Invoke(gameRequest);
                OnGameRequestListUpdated?.Invoke(GameRequestsCache);
            };

            _ = Friends.RemoveGameRequest(targetPlayerId, (gameInfo) => removeFromCache?.Invoke(gameInfo));
        }

        /// <summary>
        /// Retrieves the list of pending game requests for the specified player and invokes the callback with the result.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the target player.</param>
        /// <param name="onComplete">Callback invoked with a list of game request PlayFabIds.</param>
        public virtual void GetGameRequests(string targetPlayerId, Action<List<FriendInfo>> onComplete)
        {
            if (string.IsNullOrEmpty(targetPlayerId)) return;

            _ = Friends.GetGameRequests(targetPlayerId, (requests) => { onComplete?.Invoke(requests); });
        }

        /// <summary>
        /// Retrieves a friend's account using a 10-digit generic ID. Pads the ID with zeros if shorter; ignores if longer than 10 characters.
        /// </summary>
        /// <param name="genericId">The unique friend identifier, padded to 10 digits if needed.</param>
        /// <param name="onComplete">Callback invoked with the friend's account or null if not found.</param>
        /// <param name="genericIdType">Type of generic ID (default is "SoloService").</param>
        public virtual void GetFriendByGenericID(string genericId, Action<Account> onComplete, string genericIdType = "AEBService")
        {
            if (IsNullOrEmpty(genericId)) return;

            if (genericId.Length > 10) return;
            genericId = genericId.PadLeft(10, '0');

            Action<FriendInfo> convertToAccout = (friendInfo) =>
            {
                if (friendInfo == null)
                {
                    onComplete?.Invoke(null);
                    return;
                }

                ConvertFriendInfoToAccount(new List<FriendInfo>() { friendInfo }, (accounts) =>
                {
                    Account friend = accounts.First();
                    onComplete?.Invoke(friend);
                });
            };

            _ = Friends.GetFriendByGenericID(genericId, genericIdType, (friendInfo) => { convertToAccout?.Invoke(friendInfo); });
        }

        /// <summary>
        /// Retrieves the Generic IDs associated with a list of PlayFab IDs for a specific ServiceName.
        /// </summary>
        /// <param name="playFabIds">A list of PlayFab IDs to query for Generic IDs.</param>
        /// <param name="serviceName">The ServiceName to filter the Generic IDs.</param>
        /// <param name="onComplete">Optional callback invoked with the result: a list of GenericIdInfo objects.</param>
        public virtual void GetGenericIds(List<string> playFabIds, string serviceName, Action<List<GenericIdInfo>> onComplete = null)
        {
            if (IsNullOrEmpty(playFabIds))
            {
                Debug.LogWarning("[PlatformFriendService] GetGenericIds failed: playFabIds list cannot be null or empty");
                onComplete?.Invoke(null);
                return;
            }

            if (string.IsNullOrEmpty(serviceName))
            {
                Debug.LogWarning("[PlatformFriendService] GetGenericIds failed: serviceName cannot be null or empty");
                onComplete?.Invoke(null);
                return;
            }

            _ = Friends.GetGenericIds(playFabIds, serviceName, (genericIds) =>
            {
                if (genericIds != null)
                    onComplete?.Invoke(genericIds);
                else
                {
                    Debug.LogWarning("[PlatformFriendService] GetGenericIds failed: no Generic IDs retrieved.");
                    onComplete?.Invoke(null);
                }
            });
        }


        #endregion

        #region Private

        /// <summary>
        /// Generic PlayFab error handler.
        /// </summary>
        /// <param name="error">PlayFabError object.</param>
        protected void OnPlayFabError(PlayFabError error)
        {
            Debug.LogError($"[PlatformFriendService] PlayFab Error: {error.GenerateErrorReport()}");
        }

        /// <summary>
        /// Checks if the given PlayFabId string is null or empty.
        /// </summary>
        /// <param name="id">The PlayFabId string to check.</param>
        /// <returns>True if null or empty, otherwise false.</returns>
        protected bool IsNullOrEmpty(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("[PlatformFriendService] RemoveFriend failed: playfabId cannot be null or empty");
                return true;
            }

            return false;
        }

        /// <summary>
        /// Checks if the given list of PlayFabIds is null or empty.
        /// </summary>
        /// <param name="ids">The list of PlayFabIds to check.</param>
        /// <returns>True if null or empty, otherwise false.</returns>
        protected bool IsNullOrEmpty(List<string> ids)
        {
            if (ids == null || ids.Count <= 0)
            {
                Debug.LogWarning("[PlatformFriendService] RemoveFriend failed: friendPlayFabIds list cannot be null or empty");
                return true;
            }
            return false;
        }

        /// <summary>
        /// Updates a specified property of accounts based on a reference key and a dictionary of updates.
        /// </summary>
        /// <typeparam name="TReferenceKey">The type of the reference key.</typeparam>
        /// <typeparam name="TValue">The type of the value to update.</typeparam>
        /// <param name="getReferenceKey">A function to get the reference key from an account.</param>
        /// <param name="setProperty">An action to set the property of the account.</param>
        /// <param name="updates">A dictionary containing updates indexed by the reference key.</param>
        protected void UpdateFriendsCacheProperty<TReferenceKey, TValue>(
            Func<Account, TReferenceKey> getReferenceKey,
            Action<Account, TValue> setProperty,
            IDictionary<TReferenceKey, TValue> updates,
            List<Account> cache
        )
        {
            if (getReferenceKey == null) throw new ArgumentNullException(nameof(getReferenceKey));
            if (setProperty == null) throw new ArgumentNullException(nameof(setProperty));
            if (updates == null) throw new ArgumentNullException(nameof(updates));

            foreach (var account in cache)
            {
                var key = getReferenceKey(account);
                if (key != null && updates.TryGetValue(key, out TValue value))
                    setProperty(account, value);
            }
        }

        /// <summary>
        /// Updates a specified property of accounts based on the PlayfabID and a dictionary of updates.
        /// </summary>
        /// <typeparam name="TValue">The type of the value to update.</typeparam>
        /// <param name="setProperty">An action to set the property of the account.</param>
        /// <param name="updates">A dictionary containing updates indexed by PlayfabID.</param>
        protected void UpdateFriendsCacheProperty<TValue>(
            Action<Account, TValue> setProperty,
            IDictionary<string, TValue> updates
        )
        {
            UpdateFriendsCacheProperty(
                account => account.Credential.PlayfabID,
                setProperty,
                updates,
                FriendsCache
            );
        }

        /// <summary>
        /// Updates a specified property of accounts in the friend request cache based on the PlayfabID 
        /// and a dictionary of updates.
        /// </summary>
        /// <typeparam name="TValue">The type of the value to update.</typeparam>
        /// <param name="setProperty">An action to set the property of the account.</param>
        /// <param name="updates">A dictionary containing updates indexed by PlayfabID.</param>
        protected void UpdateFriendRequestsCacheProperty<TValue>(
            Action<Account, TValue> setProperty,
            IDictionary<string, TValue> updates
        )
        {
            UpdateFriendsCacheProperty(
                account => account.Credential.PlayfabID,
                setProperty,
                updates,
                FriendRequestsCache
            );
        }

        /// <summary>
        /// Updates a specified property of accounts in the game request cache based on the PlayfabID 
        /// and a dictionary of updates.
        /// </summary>
        /// <typeparam name="TValue">The type of the value to update.</typeparam>
        /// <param name="setProperty">An action to set the property of the account.</param>
        /// <param name="updates">A dictionary containing updates indexed by PlayfabID.</param>
        protected void UpdateGameRequestsCacheProperty<TValue>(
            Action<Account, TValue> setProperty,
            IDictionary<string, TValue> updates
        )
        {
            UpdateFriendsCacheProperty(
                account => account.Credential.PlayfabID,
                setProperty,
                updates,
                GameRequestsCache
            );
        }

        /// <summary>
        /// Converts a list of FriendInfo objects to a list of Account objects, including fetching generic IDs.
        /// </summary>
        /// <param name="friendInfos">The list of FriendInfo objects to convert.</param>
        /// <param name="onComplete">An action to invoke with the list of converted Account objects.</param>
        protected void ConvertFriendInfoToAccount(
                       List<FriendInfo> friendInfos,
                       Action<List<Account>> onComplete)
        {
            if (friendInfos == null || friendInfos.Count == 0)
            {
                Debug.LogWarning("[PlatformFriendService] Friend list is null or empty.");
                onComplete?.Invoke(new List<Account>());
                return;
            }

            var accounts = new List<Account>();
            var playFabIds = friendInfos.Select(f => f.FriendPlayFabId).ToList();

            Dictionary<string, Status?> onlineStates = null;
            Dictionary<string, DateTime?> lastLoginTimes = null;
            Dictionary<string, string> levels = null;
            Dictionary<string, Platform?> platforms = null;
            Dictionary<string, Sprite> avatars = null;
            Dictionary<string, string> genericIds = null;

            int dataFetchCount = 6;
            Action checkAllDataFetched = () =>
            {
                dataFetchCount--;
                if (dataFetchCount > 0)
                    return;

                foreach (var friendInfo in friendInfos)
                {
                    string playFabId = friendInfo.FriendPlayFabId;

                    Status? state = null;
                    DateTime? lastLoginTime = null;
                    string level = null;
                    Platform? platform = null;
                    Sprite avatar = null;
                    string genericId = null;

                    onlineStates?.TryGetValue(playFabId, out state);
                    lastLoginTimes?.TryGetValue(playFabId, out lastLoginTime);
                    levels?.TryGetValue(playFabId, out level);
                    platforms?.TryGetValue(playFabId, out platform);
                    genericIds?.TryGetValue(playFabId, out genericId);
                    avatars?.TryGetValue(playFabId, out avatar);

                    var account = new Account
                    {
                        Credential = new Credential
                        {
                            PlayfabID = playFabId,
                            Platform = platform,
                            GenericID = genericId // Assign the generic ID to the credential
                        },
                        Profile = new Profile
                        {
                            UserName = friendInfo.TitleDisplayName ?? friendInfo.Username,
                            Level = level,
                            LastLogInTime = lastLoginTime,
                            Status = state,
                            Avatar = new Base.Avatar(friendInfo.Profile?.AvatarUrl, avatar)
                        }
                    };

                    accounts.Add(account);
                }

                onComplete?.Invoke(accounts);
            };

            GetStatuses(playFabIds, (result) =>
            {
                onlineStates = result;
                checkAllDataFetched();
            });

            GetLastLoginTimes(playFabIds, (result) =>
            {
                lastLoginTimes = result;
                checkAllDataFetched();
            });

            GetLevels(playFabIds, (result) =>
            {
                levels = result;
                checkAllDataFetched();
            });

            GetPlatforms(playFabIds, (result) =>
            {
                platforms = result;
                checkAllDataFetched();
            });

            GetSprites(friendInfos.Select(f => f.Profile?.AvatarUrl).ToList(), (result) =>
            {
                if (result != null)
                {
                    avatars = friendInfos.Zip(result, (info, sprite) => new { info.FriendPlayFabId, sprite })
                                         .ToDictionary(x => x.FriendPlayFabId, x => x.sprite);
                }
                checkAllDataFetched();
            });

            GetGenericIds(playFabIds, ServiceTypeUtility.GetServiceName(ServiceType.AEB), (genericIdList) =>
            {
                if (genericIdList != null)
                    genericIds = genericIdList.ToDictionary(g => g.PlayFabId, g => g.GenericId);
                else
                    genericIds = new Dictionary<string, string>();

                checkAllDataFetched();
            });
        }

        #endregion
    }
}
