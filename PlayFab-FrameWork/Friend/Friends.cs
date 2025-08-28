using PlayFab;
using PlayFab.ClientModels;
using AEB.PlayFab.Automation;
using AEB.PlayFab.Base;
using AEB.PlayFab.Players;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace AEB.PlayFab.Friend
{
    /// <summary>
    /// Manages friend-related operations such as retrieving, adding, and removing friends in PlayFab.
    /// </summary>
    public static class Friends
    {
        #region Events

        /// <summary>
        /// Event triggered for logging messages.
        /// </summary>
        public static event Action<string> OnLog;

        /// <summary>
        /// Event triggered when the friends list is successfully retrieved. Provides a list of FriendInfo.
        /// </summary>
        public static event Action<List<FriendInfo>> OnFriendsListRetrieved;

        /// <summary>
        /// Event triggered when a friend is successfully added. Provides the friend's PlayFabId.
        /// </summary>
        public static event Action<string> OnFriendAdded;

        /// <summary>
        /// Event triggered when a friend is successfully removed. Provides the friend's PlayFabId.
        /// </summary>
        public static event Action<string> OnFriendRemoved;

        /// <summary>
        /// Event triggered when a friend request is successfully sent. Provides the target player's FriendInfo.
        /// </summary>
        public static event Action<FriendInfo> OnFriendRequestSent;

        /// <summary>
        /// Event triggered when a friend request is successfully removed. Provides the target player's FriendInfo.
        /// </summary>
        public static event Action<FriendInfo> OnFriendRequestRemoved;

        /// <summary>
        /// Event triggered when the last login time for a friend is retrieved. Provides the friend's PlayFabId and the last login time.
        /// </summary>
        public static event Action<string, DateTime?> OnFriendLastLoginRetrieved;

        /// <summary>
        /// Event triggered when the online state of a friend is retrieved. Provides the friend's PlayFabId and their online state.
        /// </summary>
        public static event Action<string, Status?> OnFriendOnlineStateRetrieved;

        /// <summary>
        /// Event triggered when the platform of a friend is retrieved. Provides the friend's PlayFabId and their platform.
        /// </summary>
        public static event Action<string, Platform?> OnFriendPlatformRetrieved;

        /// <summary>
        /// Event triggered when a friend's level is successfully retrieved.
        /// </summary>
        public static event Action<string, string> OnFriendLevelRetrieved;

        /// <summary>
        /// Event triggered when a game request is successfully sent to a friend.
        /// </summary>
        public static event Action<FriendInfo> OnGameRequestSent;

        /// <summary>
        /// Event triggered when a game request is removed or cancelled.
        /// </summary>
        public static event Action<FriendInfo> OnGameRequestRemoved;

        /// <summary>
        /// Event triggered after a game requests reset operation is completed.
        /// </summary>
        public static event Action<string, bool> OnGameRequestsReset;

        #endregion

        #region Public

        /// <summary>
        /// Retrieves the list of friends for the current player.
        /// </summary>
        /// <returns>A task representing the asynchronous operation. The result is a list of friends.</returns>
        public static async Task<List<FriendInfo>> GetFriendsList(ExternalFriendSources? externalPlatformFriends = null, Action<List<FriendInfo>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<List<FriendInfo>>();

            PlayFabClientAPI.GetFriendsList(new GetFriendsListRequest()
            {
                ExternalPlatformFriends = externalPlatformFriends,
                ProfileConstraints = new PlayerProfileViewConstraints()
                {
                    ShowDisplayName = true,
                    ShowAvatarUrl = true,
                    ShowLastLogin = true,
                }
            }, result =>
            {
                OnLog?.Invoke("Friends list retrieved successfully");
                OnFriendsListRetrieved?.Invoke(result.Friends);
                onComplete?.Invoke(result.Friends);
                tcs.SetResult(result.Friends);
            }, error =>
            {
                OnLog?.Invoke($"Error retrieving friends list: {error.ErrorMessage}");
                onComplete?.Invoke(null);
                tcs.SetResult(null);
            });

            return await tcs.Task;
        }


        /// <summary>
        /// Directly adds a friend by their PlayFabId using the PlayFabClientAPI and returns the friend's information.
        /// Note: This method does not handle any friend request logic. It simply adds the target player as a friend without any server-side friend request management.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the player to be added as a friend.</param>
        /// <param name="onComplete">Optional callback invoked with the FriendInfo of the added friend or null if the operation fails.</param>
        /// <returns>A Task representing the asynchronous operation, returning a FriendInfo object if the friend is added successfully, or null if not.</returns>
        public static async Task<FriendInfo> Add(string targetPlayerId, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();
            FriendInfo friendInfo = null;

            PlayFabClientAPI.AddFriend(new AddFriendRequest
            {
                FriendPlayFabId = targetPlayerId
            }, async result =>
            {
                OnLog?.Invoke($"Friend {targetPlayerId} added successfully");
                OnFriendAdded?.Invoke(targetPlayerId);

                friendInfo = await CreateFriendInfo(targetPlayerId);

                tcs.SetResult(friendInfo);
                onComplete?.Invoke(friendInfo);
            }, error =>
            {
                OnLog?.Invoke($"Error adding friend {targetPlayerId}: {error.ErrorMessage}");
                tcs.SetResult(null);
                onComplete?.Invoke(null);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Adds a friend by using a Cloud Script call to execute the addFriend function, passing in both the requesting and target PlayFabIds.
        /// Note: This method handles friend requests automatically on the server side, ensuring that friend request management, such as removing pending requests, is processed appropriately.
        /// </summary>
        /// <param name="requestingPlayFabId">The PlayFabId of the player who is making the friend request.</param>
        /// <param name="targetPlayFabId">The PlayFabId of the player to be added as a friend.</param>
        /// <param name="onComplete">Optional callback invoked with the FriendInfo of the added friend or null if the operation fails.</param>
        /// <returns>A Task representing the asynchronous operation, returning a FriendInfo object if the friend is added successfully, or null if not.</returns>
        public static async Task<FriendInfo> Add(string requestingPlayFabId, string targetPlayFabId, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();
            var functionParameter = new
            {
                requestingPlayFabId = requestingPlayFabId,
                targetPlayFabId = targetPlayFabId
            };

            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.ADD_FRIEND, functionParameter);
            FriendInfo friendInfo = null;

            if (result)
                friendInfo = await CreateFriendInfo(targetPlayFabId);

            OnLog?.Invoke($"Friend Add result : {result}");
            tcs.SetResult(friendInfo);
            onComplete?.Invoke(friendInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Removes a friend by PlayFabId.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the friend to remove.</param>
        /// <returns>A task representing the asynchronous operation.</returns>
        public static async Task<FriendInfo> Remove(string targetPlayerId, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();
            FriendInfo removedFriendInfo = await CreateFriendInfo(targetPlayerId);

            PlayFabClientAPI.RemoveFriend(new RemoveFriendRequest
            {
                FriendPlayFabId = targetPlayerId
            }, result =>
            {
                OnLog?.Invoke($"Friend {targetPlayerId} removed successfully");
                OnFriendRemoved?.Invoke(targetPlayerId);
                tcs.SetResult(removedFriendInfo);
            }, error =>
            {
                OnLog?.Invoke($"Error removing friend {targetPlayerId}: {error.ErrorMessage}");
                tcs.SetResult(null);
            });

            onComplete?.Invoke(removedFriendInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the last login time of a friend by PlayFabId.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback with the last login time as a DateTime?, or null if unavailable.</param>
        public async static Task<DateTime?> GetLastLoginTime(string targetPlayerId, Action<DateTime?> onComplete = null)
        {
            DateTime? lastLoginTime = null;
            var tcs = new TaskCompletionSource<DateTime?>();

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.LAST_LOGIN_TIME, (key, value) =>
            {
                if (value != null && DateTime.TryParse(value, out DateTime lastLogin))
                    lastLoginTime = lastLogin;

                OnFriendLastLoginRetrieved?.Invoke(targetPlayerId, lastLoginTime);
                tcs.SetResult(lastLoginTime);
                onComplete?.Invoke(lastLoginTime);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the last login times for a list of friends by PlayFabIds via a PlayFab Cloud Script call.
        /// </summary>
        /// <param name="targetPlayerIds">A list of PlayFabIds of the friends.</param>
        /// <param name="onComplete">Callback with a dictionary of PlayFabId to DateTime? representing the last login time (null if not available).</param>
        /// <returns>A Task representing the asynchronous operation, returning a dictionary of PlayFabId to DateTime? representing the last login time.</returns>
        public async static Task<Dictionary<string, DateTime?>> GetLastLoginTimes(List<string> targetPlayerIds, Action<Dictionary<string, DateTime?>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<Dictionary<string, DateTime?>>();
            var functionParameter = new { targetPlayerIds = targetPlayerIds };
            var result = await CloudScript.ExecuteCloudFunction<FriendsLastLoginTimeResult>(CloudScript.GET_FRIENDS_LAST_LOGIN_TIME, functionParameter);
            var lastLoginTimes = new Dictionary<string, DateTime?>();

            if (result?.FriendsLastLoginTime != null)
            {
                foreach (var friendLoginTime in result.FriendsLastLoginTime)
                {
                    DateTime? parsedDateTime = null;

                    if (!string.IsNullOrEmpty(friendLoginTime.LastLoginTime))
                        if (DateTime.TryParse(friendLoginTime.LastLoginTime, out DateTime loginTime))
                            parsedDateTime = loginTime;

                    lastLoginTimes[friendLoginTime.PlayFabId] = parsedDateTime;
                    OnFriendLastLoginRetrieved?.Invoke(friendLoginTime.PlayFabId, parsedDateTime);
                }          
            }

            tcs.SetResult(lastLoginTimes);
            onComplete?.Invoke(lastLoginTimes);
            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the online status of a friend by PlayFabId.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback with the online status (true or false).</param>
        /// <returns>A Task that represents the asynchronous operation and returns the online state.</returns>
        public async static Task<Status?> GetOnlineState(string targetPlayerId, Action<Status?> onComplete = null             )
        {
            var tcs = new TaskCompletionSource<Status?>();
            Status? friendStatus = null;

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.STATUS, (key, value) =>
            {
                if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, true, out Status parsedStatus))
                    friendStatus = parsedStatus;

                OnFriendOnlineStateRetrieved?.Invoke(targetPlayerId, friendStatus);
                tcs.SetResult(friendStatus);
                onComplete?.Invoke(friendStatus);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the online statuses for a list of friends by PlayFabIds via a PlayFab Cloud Script call.
        /// </summary>
        /// <param name="targetPlayerIds">A list of PlayFabIds of the friends.</param>
        /// <param name="onComplete">Callback with a dictionary of PlayFabId to bool representing the online status (true for online, false for offline).</param>
        /// <returns>A Task representing the asynchronous operation, returning a dictionary of PlayFabId to bool representing the online status.</returns>
        public async static Task<Dictionary<string, Status?>> GetOnlineStates(List<string> targetPlayerIds, Action<Dictionary<string, Status?>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<Dictionary<string, Status?>>();
            var functionParameter = new { targetPlayerIds = targetPlayerIds };
            var result = await CloudScript.ExecuteCloudFunction<FriendsStatusResult>(CloudScript.GET_FRIENDS_ONLINE_STATUS, functionParameter);
            var onlineStates = new Dictionary<string, Status?>();

            if (result?.FriendsStatus != null)
                foreach (var friendStatus in result.FriendsStatus)
                {
                    Status? parsedStatus = null;
                    if (Enum.TryParse(friendStatus.Status, true, out Status platform))
                        parsedStatus = platform;

                    onlineStates[friendStatus.PlayFabId] = parsedStatus;
                    OnFriendOnlineStateRetrieved?.Invoke(friendStatus.PlayFabId, parsedStatus);
                }

            tcs.SetResult(onlineStates);
            onComplete?.Invoke(onlineStates);
            return await tcs.Task;
        }

        /// <summary>
        /// Asynchronously retrieves the platform of a specific friend by their PlayFabId.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback invoked with the friend's platform.</param>
        /// <returns>A Task that returns the friend's platform as a nullable enum.</returns>
        public async static Task<Platform?> GetPlatform(string targetPlayerId, Action<Platform?> onComplete = null)
        {
            var tcs = new TaskCompletionSource<Platform?>();
            Platform? friendPlatform = null;

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.PLATFORM, (key, value) =>
            {
                if (!string.IsNullOrEmpty(value) && Enum.TryParse(value, true, out Platform parsedPlatform))
                    friendPlatform = parsedPlatform;

                OnFriendPlatformRetrieved?.Invoke(targetPlayerId, friendPlatform);
                tcs.SetResult(friendPlatform);
                onComplete?.Invoke(friendPlatform);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Asynchronously retrieves the platforms of multiple friends by their PlayFabIds.
        /// </summary>
        /// <param name="targetPlayerIds">List of friends' PlayFabIds.</param>
        /// <param name="onComplete">Callback invoked with a dictionary mapping PlayFabIds to platforms.</param>
        /// <returns>A Task that returns a dictionary of PlayFabIds and their corresponding platforms.</returns>
        public async static Task<Dictionary<string, Platform?>> GetPlatforms(List<string> targetPlayerIds, Action<Dictionary<string, Platform?>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<Dictionary<string, Platform?>>();
            var functionParameter = new { targetPlayerIds = targetPlayerIds };
            var result = await CloudScript.ExecuteCloudFunction<FriendsPlatformResult>(CloudScript.GET_FRIENDS_PLATFORM, functionParameter);
            var platforms = new Dictionary<string, Platform?>();

            if (result?.FriendsPlatform != null)
                foreach (var friendPlatform in result.FriendsPlatform)
                {
                    Platform? parsedPlatform = null;
                    if (Enum.TryParse(friendPlatform.Platform, true, out Platform platform))
                        parsedPlatform = platform;

                    platforms[friendPlatform.PlayFabId] = parsedPlatform;
                    OnFriendPlatformRetrieved?.Invoke(friendPlatform.PlayFabId, parsedPlatform);
                }

            tcs.SetResult(platforms);
            onComplete?.Invoke(platforms);
            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the level of a friend by PlayFabId.
        /// </summary>
        /// <param name="targetPlayerId">The PlayFabId of the friend.</param>
        /// <param name="onComplete">Callback with the level as a string.</param>
        /// <returns>A Task that represents the asynchronous operation and returns the level.</returns>
        public async static Task<string> GetLevel(string targetPlayerId, Action<string> onComplete = null)
        {
            var tcs = new TaskCompletionSource<string>();
            string level = "0";

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.LEVEL, (key, value) =>
            {
                if (!string.IsNullOrEmpty(value))
                    level = value;

                OnFriendLevelRetrieved?.Invoke(targetPlayerId, level);
                tcs.SetResult(level);
                onComplete?.Invoke(level);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the levels for a list of friends by PlayFabIds via a PlayFab Cloud Script call.
        /// </summary>
        /// <param name="targetPlayerIds">A list of PlayFabIds of the friends.</param>
        /// <param name="onComplete">Callback with a dictionary of PlayFabId to string representing the level.</param>
        /// <returns>A Task representing the asynchronous operation, returning a dictionary of PlayFabId to string representing the levels.</returns>
        public async static Task<Dictionary<string, string>> GetLevels(List<string> targetPlayerIds, Action<Dictionary<string, string>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<Dictionary<string, string>>();
            var functionParameter = new { targetPlayerIds = targetPlayerIds };
            var result = await CloudScript.ExecuteCloudFunction<FriendsLevelResult>(CloudScript.GET_FRIENDS_LEVEL, functionParameter);
            var levels = new Dictionary<string, string>();

            if (result?.FriendsLevel != null)
            {
                foreach (var friendLevel in result.FriendsLevel)
                {
                    levels[friendLevel.PlayFabId] = friendLevel.Level;
                    OnFriendLevelRetrieved?.Invoke(friendLevel.PlayFabId, friendLevel.Level);
                }
            }

            tcs.SetResult(levels);
            onComplete?.Invoke(levels);
            return await tcs.Task;
        }

        /// <summary>
        /// Sends a friend request to the specified player.
        /// </summary>
        /// <param name="targetPlayFabId">The PlayFabId of the player to send a friend request to.</param>
        /// <param name="onComplete">Optional callback invoked upon completion with a success flag and message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public static async Task<FriendInfo> AddFriendRequest(string targetPlayFabId, Action<FriendInfo> onComplate = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();

            var functionParameter = new { targetPlayerId = targetPlayFabId };
            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.ADD_FRIEND_REQUEST, functionParameter);
            FriendInfo friendInfo = null;

            if (result)
                friendInfo = await CreateFriendInfo(targetPlayFabId);

            OnLog?.Invoke($"Friend request result : {result} ");
            OnFriendRequestSent?.Invoke(friendInfo);
            tcs.SetResult(friendInfo);
            onComplate?.Invoke(friendInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Removes a previously sent friend request to the specified player.
        /// </summary>
        /// <param name="targetPlayFabId">The PlayFabId of the player to remove the friend request from.</param>
        /// <param name="onComplete">Optional callback invoked upon completion with a success flag and message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public static async Task<FriendInfo> RemoveFriendRequest(string targetPlayFabId, Action<FriendInfo> onComplate = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();

            var functionParameter = new { targetPlayerId = targetPlayFabId };
            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.REMOVE_FRIEND_REQUEST, functionParameter);
            FriendInfo friendInfo = null;

            if (result)
                friendInfo = await CreateFriendInfo(targetPlayFabId);

            OnLog?.Invoke($"Friend request result : {friendInfo} ");
            OnFriendRequestRemoved?.Invoke(friendInfo);
            tcs.SetResult(friendInfo);
            onComplate?.Invoke(friendInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the list of friend requests sent to the current player.
        /// </summary>
        /// <param name="onComplete">Optional callback invoked with the list of friend request FriendInfo.</param>
        /// <returns>A Task representing the asynchronous operation, returning a list of FriendInfo.</returns>
        public static async Task<List<FriendInfo>> GetFriendRequests(string targetPlayerId, Action<List<FriendInfo>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<List<FriendInfo>>();

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.FRIEND_REQUESTS, async (key, value) =>
            {
                // NOTE: There is no proper JSON deserialization implemented. Consider improving here.
                List<string> friendRequestIds = new List<string>();
                if (!string.IsNullOrEmpty(value) && value != "[]")
                {
                    value = value.Trim('[', ']').Replace("\"", "");
                    friendRequestIds = value.Split(',').Select(id => id.Trim()).ToList();
                }
             
                var friendInfoTasks = friendRequestIds.Select(playFabId => CreateFriendInfo(playFabId));
                var friendInfos = await Task.WhenAll(friendInfoTasks);

                var validFriendInfos = friendInfos.Where(fi => fi != null).ToList();

                OnLog?.Invoke("Get Friend requests result is successful.");
                onComplete?.Invoke(validFriendInfos);
                tcs.SetResult(validFriendInfos);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the list of game requests sent to the current player.
        /// </summary>
        /// <param name="onComplete">Optional callback invoked with the list of game request `FriendInfo`.</param>
        /// <returns>A Task representing the asynchronous operation, returning a list of FriendInfo.</returns>
        public static async Task<List<FriendInfo>> GetGameRequests(string targetPlayerId, Action<List<FriendInfo>> onComplete = null)
        {
            var tcs = new TaskCompletionSource<List<FriendInfo>>();

            await PlayerData.GetUserData(targetPlayerId, PlayerData.Keys.GAME_REQUESTS, async (key, value) =>
            {
                // NOTE: There is no proper JSON deserialization implemented. Consider improving here.
                List<string> gameRequestIds = new List<string>();
                if (!string.IsNullOrEmpty(value) && value != "[]")
                {
                    value = value.Trim('[', ']').Replace("\"", "");
                    gameRequestIds = value.Split(',').Select(id => id.Trim()).ToList();
                }

                var gameInfoTasks = gameRequestIds.Select(playFabId => CreateFriendInfo(playFabId));
                var gameInfos = await Task.WhenAll(gameInfoTasks);
                var validGameInfos = gameInfos.Where(gi => gi != null).ToList();

                OnLog?.Invoke("Get Game requests result is successful.");
                onComplete?.Invoke(validGameInfos);
                tcs.SetResult(validGameInfos);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Sends a game request to the specified player.
        /// </summary>
        /// <param name="targetPlayFabId">The PlayFabId of the player to send a game request to.</param>
        /// <param name="onComplete">Optional callback invoked upon completion with a success flag and message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public static async Task<FriendInfo> AddGameRequest(string targetPlayFabId, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();

            var functionParameter = new { targetPlayerId = targetPlayFabId };
            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.ADD_GAME_REQUEST, functionParameter);
            FriendInfo friendInfo = null;

            if (result)
                friendInfo = await CreateFriendInfo(targetPlayFabId);

            OnLog?.Invoke($"Game request result : {result} ");
            OnGameRequestSent?.Invoke(friendInfo);
            tcs.SetResult(friendInfo);
            onComplete?.Invoke(friendInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Removes a previously sent game request to the specified player.
        /// </summary>
        /// <param name="targetPlayFabId">The PlayFabId of the player to remove the game request from.</param>
        /// <param name="onComplete">Optional callback invoked upon completion with a success flag and message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public static async Task<FriendInfo> RemoveGameRequest(string targetPlayFabId, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();

            var functionParameter = new { targetPlayerId = targetPlayFabId };
            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.REMOVE_GAME_REQUEST, functionParameter);
            FriendInfo gameInfo = null;

            if (result)
                gameInfo = await CreateFriendInfo(targetPlayFabId);

            OnLog?.Invoke($"Game request result : {gameInfo} ");
            OnGameRequestRemoved?.Invoke(gameInfo);
            tcs.SetResult(gameInfo);
            onComplete?.Invoke(gameInfo);
            return await tcs.Task;
        }

        /// <summary>
        /// Resets all game requests for the specified player by setting them to null.
        /// </summary>
        /// <param name="targetPlayFabId">The PlayFabId of the player whose game requests should be reset.</param>
        /// <param name="onComplete">Optional callback invoked upon completion with a success flag and message.</param>
        /// <returns>A Task representing the asynchronous operation.</returns>
        public static async Task<bool> ResetGameRequests(string targetPlayFabId, Action<bool> onComplete = null)
        {
            var tcs = new TaskCompletionSource<bool>();

            var functionParameter = new { targetPlayerId = targetPlayFabId };
            var result = await CloudScript.ExecuteCloudFunction<bool>(CloudScript.RESET_GAME_REQUESTS, functionParameter);

            OnLog?.Invoke($"Reset game requests result: {result}");
            OnGameRequestsReset?.Invoke(targetPlayFabId, result);
            tcs.SetResult(result);
            onComplete?.Invoke(result);
            return await tcs.Task;
        }


        /// <summary>
        /// Retrieves the FriendInfo of a player by using a generic ID.
        /// </summary>
        /// <param name="genericId">The generic ID of the player.</param>
        /// <param name="genericIdType">The type of the generic ID (e.g., Facebook, Steam, etc.).</param>
        /// <param name="onComplete">Optional callback invoked with the FriendInfo of the player or null if the operation fails.</param>
        /// <returns>A Task representing the asynchronous operation, returning a FriendInfo object if the player is found successfully, or null if not.</returns>
        public static async Task<FriendInfo> GetFriendByGenericID(string genericId, string genericIdType, Action<FriendInfo> onComplete = null)
        {
            var tcs = new TaskCompletionSource<FriendInfo>();

            PlayFabClientAPI.GetPlayFabIDsFromGenericIDs(new GetPlayFabIDsFromGenericIDsRequest
            {
                GenericIDs = new List<GenericServiceId>
                {
                    new GenericServiceId
                    {
                        UserId = genericId,
                        ServiceName = genericIdType
                    }
                }
            }, async result =>
            {
                if (result.Data != null && result.Data.Count > 0 && !string.IsNullOrEmpty(result.Data[0].PlayFabId))
                {
                    var playFabId = result.Data[0].PlayFabId;
                    var friendInfo = await CreateFriendInfo(playFabId);

                    OnLog?.Invoke($"Successfully retrieved FriendInfo for generic ID: {genericId}");
                    tcs.SetResult(friendInfo);
                    onComplete?.Invoke(friendInfo);
                }
                else
                {
                    OnLog?.Invoke($"No PlayFab ID found for the given generic ID: {genericId}");
                    tcs.SetResult(null);
                    onComplete?.Invoke(null);
                }
            }, error =>
            {
                OnLog?.Invoke($"Error retrieving PlayFab ID from generic ID: {error.ErrorMessage}");
                tcs.SetResult(null);
                onComplete?.Invoke(null);
            });

            return await tcs.Task;
        }

        /// <summary>
        /// Retrieves the Generic IDs associated with a list of PlayFab IDs for a specific ServiceName by calling a Cloud Script function.
        /// </summary>
        /// <param name="playFabIds">A list of PlayFab IDs to query for Generic IDs.</param>
        /// <param name="serviceName">The ServiceName to filter the Generic IDs.</param>
        /// <param name="onComplete">Optional callback invoked with the result: a list of GenericIdInfo objects.</param>
        /// <returns>
        /// A Task representing the asynchronous operation, returning a list of GenericIdInfo objects.
        /// </returns>
        public static async Task<List<GenericIdInfo>> GetGenericIds(List<string> playFabIds, string serviceName, Action<List<GenericIdInfo>> onComplete = null)
        {
            if (playFabIds == null || !playFabIds.Any())
            {
                OnLog?.Invoke("No PlayFab IDs provided.");
                onComplete?.Invoke(null);
                return null;
            }

            if (string.IsNullOrEmpty(serviceName))
            {
                OnLog?.Invoke("No ServiceName provided.");
                onComplete?.Invoke(null);
                return null;
            }

            var tcs = new TaskCompletionSource<List<GenericIdInfo>>();

            var functionParameter = new
            {
                playFabIds = playFabIds,
                serviceName = serviceName
            };

            var result = await CloudScript.ExecuteCloudFunction<GetGenericIdsResult>(CloudScript.GET_GENERIC_IDS, functionParameter);

            if (result?.GenericIds != null)
            {
                OnLog?.Invoke("Generic IDs retrieved successfully.");
                tcs.SetResult(result.GenericIds);
                onComplete?.Invoke(result.GenericIds);
            }
            else
            {
                OnLog?.Invoke("Failed to retrieve Generic IDs.");
                tcs.SetResult(null);
                onComplete?.Invoke(null);
            }

            return await tcs.Task;
        }

        #endregion

        #region Private

        /// <summary>
        /// Asynchronously creates a <see cref="FriendInfo"/> object for a given PlayFab ID by retrieving account information.
        /// </summary>
        /// <param name="playFabId">The PlayFab ID of the friend for whom the information is being retrieved.</param>
        /// <returns>
        /// A <see cref="Task"/> that resolves to a <see cref="FriendInfo"/> object containing the friend's details,
        /// or null if the account information retrieval fails.
        /// </returns>
        static async Task<FriendInfo> CreateFriendInfo(string playFabId)
        {
            var accountInfoTcs = new TaskCompletionSource<FriendInfo>();
            var request = new GetAccountInfoRequest { PlayFabId = playFabId };

            PlayFabClientAPI.GetAccountInfo(request, result =>
            {
                var accountInfo = result.AccountInfo;

                var friendInfo = new FriendInfo
                {
                    FriendPlayFabId = playFabId,
                    Username = accountInfo.Username,
                    TitleDisplayName = accountInfo.TitleInfo?.DisplayName,
                    Profile = new PlayerProfileModel { AvatarUrl = accountInfo.TitleInfo?.AvatarUrl },
                };

                accountInfoTcs.SetResult(friendInfo);
            }, error =>
            {
                OnLog?.Invoke($"Failed to get account info for {playFabId}: {error.ErrorMessage}");
                accountInfoTcs.SetResult(null);
            });

            return await accountInfoTcs.Task;
        }

        #endregion
    }
}
