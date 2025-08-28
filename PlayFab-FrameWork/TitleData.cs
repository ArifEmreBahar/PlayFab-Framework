using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using PlayFab;
using PlayFab.ClientModels;
using UnityEngine.Events;

namespace AEB.PlayFab.Content
{
    public static class TitleData
    {
        public static UnityEvent<string> onLog = new UnityEvent<string>();
        public static UnityEvent<string, string> onTitleDataRetrieved = new UnityEvent<string, string>();

        public static class Keys
        {
            public static class Character
            {
                public static string RESIZE_THRESHOLD = "rharacter_resizeThreshold";
                public static string MIN_HEIGHT = "character_minHeight";
                public static string MAX_HEIGHT = "character_maxHeight";
                public static string COLORS = "character_colors";
            }
            public static class System
            {
                public static class Notification
                {
                    public static string NOTIFICATIONS = "notifications";
                }
                public static class Announcement
                {
                    public static string ANNOUNCEMENTS = "announcements";
                }
            }
        }

        public static async Task GetTitleData(string key, Action<string, string> getTitleData)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.GetTitleData(new GetTitleDataRequest
            {
                Keys = new List<string> { key }
            }, result =>
            {
                onLog?.Invoke("Title data retrieved successfully");
                string data = result.Data.ContainsKey(key) ? result.Data[key] : null;
                onTitleDataRetrieved.Invoke(key, data);
                getTitleData?.Invoke(key, data);
                tcs.SetResult(true);

            }, error =>
            {
                onLog?.Invoke($"Could not retrieve title data | {error.ErrorMessage}");
                getTitleData?.Invoke(key, null);
                tcs.SetResult(false);
            });

            await tcs.Task;
        }

        public static async Task<bool> HasTitleData(string key)
        {
            var tcs = new TaskCompletionSource<bool>();

            PlayFabClientAPI.GetTitleData(new GetTitleDataRequest
            {
                Keys = new List<string> { key }
            }, result =>
            {
                onLog?.Invoke("Has title data retrieved successfully");
                tcs.SetResult(result.Data.ContainsKey(key));

            }, error =>
            {
                onLog?.Invoke($"Could not retrieve has title data request | {error.ErrorMessage}");
                tcs.SetResult(false);
            });

            return await tcs.Task;
        }
    }
}
