using PlayFab;
using PlayFab.ClientModels;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace AEB.PlayFab.Automation
{
    /// <summary>
    /// Provides functionalities to execute cloud functions on PlayFab.
    /// </summary>
    public static class CloudScript
    {
        #region Consts

        /// <summary>
        /// Name of the function to get the spawn index. Returns int. Parameter name is 'level'.
        /// </summary>
        public const string GET_SPAWN_INDEX = "getSpawnIndex";

        /// <summary>
        /// Name of the function to get the scene index. Returns int. Parameter name is 'level'.
        /// </summary>
        public const string GET_SCENE_INDEX = "getSceneIndex";

        /// <summary>
        /// Name of the function to get scene elevation. Returns Vector2. Parameter name is 'sceneIndex'.
        /// </summary>
        public const string GET_SCENE_ELEVATION = "getSceneElevation";

        /// <summary>
        /// The name of the cloud function used to retrieve the online statuses of friends.
        /// </summary>
        public const string GET_FRIENDS_ONLINE_STATUS = "getFriendsOnlineStatus";

        /// <summary>
        /// The name of the cloud function used to retrieve the last login times of friends.
        /// </summary>
        public const string GET_FRIENDS_LAST_LOGIN_TIME = "getFriendsLastLoginTime";

        /// <summary>
        /// The name of the cloud function used to retrieve the platforms of friends.
        /// </summary>
        public const string GET_FRIENDS_PLATFORM = "getFriendsPlatform";

        /// <summary>
        /// The name of the cloud function used to send a friend request.
        /// </summary>
        public const string ADD_FRIEND_REQUEST = "addFriendRequest";

        /// <summary>
        /// The name of the cloud function used to remove a friend request.
        /// </summary>
        public const string REMOVE_FRIEND_REQUEST = "removeFriendRequest";

        /// <summary>
        /// Cloud function name for adding a game request.
        /// </summary>
        public const string ADD_GAME_REQUEST = "addGameRequest";

        /// <summary>
        /// Cloud function name for removing a game request.
        /// </summary>
        public const string REMOVE_GAME_REQUEST = "removeGameRequest";

        /// <summary>
        /// The name of the cloud function used to reset all game requests for a specified player.
        /// </summary>
        public const string RESET_GAME_REQUESTS = "resetGameRequests";

        /// <summary>
        /// Cloud function name for retrieving the levels of friends.
        /// </summary>
        public const string GET_FRIENDS_LEVEL = "getFriendsLevel";

        /// <summary>
        /// Cloud function name for adding a friend.
        /// </summary>
        public const string ADD_FRIEND = "addFriend";

        /// <summary>
        /// The name of the cloud script function that generates a unique room name for the player.
        /// </summary>
        public const string GENERATE_ROOM_NAME = "generateRoomName";

        /// <summary>
        /// The name of the CloudScript function to retrieve a Steam avatar URL.
        /// </summary>
        public const string GET_STEAM_AVATAR_URL = "getSteamAvatarUrl";

        /// <summary>
        /// The name of the function used to add friends by their IDs.
        /// </summary>
        public const string ADD_FRIENDS_FROM_IDS = "addFriendsFromIDs";

        /// <summary>
        /// The name of the Cloud Script function used to retrieve generic IDs for a list of PlayFab IDs and a specific service name.
        /// </summary>
        public const string GET_GENERIC_IDS = "getGenericIds";

        #endregion

        #region Public

        /// <summary>
        /// Executes a cloud function with the specified name and parameter on PlayFab.
        /// </summary>
        /// <typeparam name="T">The expected return type of the cloud function.</typeparam>
        /// <param name="functionName">The name of the cloud function to execute.</param>
        /// <param name="functionParameter">The parameter to pass to the cloud function, if any.</param>
        /// <returns>A task that represents the asynchronous operation, with the result of executing the cloud function.</returns>
        public static async Task<T> ExecuteCloudFunction<T>(string functionName, object functionParameter = null)
        {
            var request = new ExecuteCloudScriptRequest
            {
                FunctionName = functionName,
                FunctionParameter = functionParameter,
                GeneratePlayStreamEvent = true
            };

            var taskCompletionSource = new TaskCompletionSource<T>();

            PlayFabClientAPI.ExecuteCloudScript(request,
                result =>
                {
                    try
                    {
                        if (result.FunctionResult == null)
                        {                         
                            // Handle null return for value types and reference types
                            if (typeof(T).IsValueType)
                            {
                                T defaultValue = default(T); 
                                taskCompletionSource.SetResult(defaultValue);
                            }
                            else
                            {
                                taskCompletionSource.SetResult(default(T));
                            }
                        }
                        else
                        {
                            // If it's a Primitive type or string
                            if (typeof(T).IsPrimitive || typeof(T) == typeof(string))
                            {
                                try
                                {
                                    T convertedResult = (T)Convert.ChangeType(result.FunctionResult, typeof(T));
                                    taskCompletionSource.SetResult(convertedResult);
                                }
                                catch (Exception conversionEx)
                                {
                                    Debug.LogError($"Error converting cloud script result to type {typeof(T).Name}: {conversionEx.Message}");
                                    taskCompletionSource.SetException(conversionEx);
                                }
                            }
                            else
                            {
                                T functionResult = JsonUtility.FromJson<T>(result.FunctionResult.ToString());
                                taskCompletionSource.SetResult(functionResult);
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.LogError($"Error processing cloud script result ({functionName}): {ex.Message}");
                        taskCompletionSource.SetException(new Exception($"Error processing cloud script result ({functionName}): {ex.Message}"));
                    }
                },
                error =>
                {
                    Debug.LogError($"Error executing cloud script ({functionName}): {error.ErrorMessage}");
                    taskCompletionSource.SetException(new Exception($"PlayFab cloud script ({functionName}) execution failed: {error.ErrorMessage}"));
                });

            return await taskCompletionSource.Task;
        }

        #endregion
    }
}
