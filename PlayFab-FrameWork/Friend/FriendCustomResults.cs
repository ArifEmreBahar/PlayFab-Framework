using System;
using System.Collections.Generic;

namespace AEB.PlayFab.Friend
{
    /// <summary>
    /// Represents a friend's online status, including their PlayFabId and whether they are online.
    /// </summary>
    [Serializable]
    public class FriendStatus
    {
        /// <summary>
        /// The PlayFabId of the friend.
        /// </summary>
        public string PlayFabId;

        /// <summary>
        /// Indicates whether the friend is currently online (true for online, false for offline).
        /// </summary>
        public string Status;
    }

    /// <summary>
    /// Represents the result of the cloud script call that retrieves the online status of multiple friends.
    /// </summary>
    [Serializable]
    public class FriendsStatusResult
    {
        /// <summary>
        /// A list of friends' online status, each represented by their PlayFabId and online state.
        /// </summary>
        public List<FriendStatus> FriendsStatus;
    }

    /// <summary>
    /// Represents a friend's last login time, including their PlayFabId and the timestamp of their last login.
    /// </summary>
    [Serializable]
    public class FriendLastLogin
    {
        /// <summary>
        /// The PlayFabId of the friend.
        /// </summary>
        public string PlayFabId;

        /// <summary>
        /// The timestamp of the friend's last login as a string.
        /// </summary>
        public string LastLoginTime;
    }

    /// <summary>
    /// Represents the result of the cloud script call that retrieves the last login times of multiple friends.
    /// </summary>
    [Serializable]
    public class FriendsLastLoginTimeResult
    {
        /// <summary>
        /// A list of friends' last login times, each represented by their PlayFabId and the last login timestamp.
        /// </summary>
        public List<FriendLastLogin> FriendsLastLoginTime;
    }

    /// <summary>
    /// Represents a friend's PlayFabId and their platform.
    /// </summary>
    [Serializable]
    public class FriendPlatform
    {
        /// <summary>
        /// The PlayFabId of the friend.
        /// </summary>
        public string PlayFabId;

        /// <summary>
        /// The platform the friend is using.
        /// </summary>
        public string Platform;
    }

    /// <summary>
    /// Represents the result of fetching friends' platform data.
    /// </summary>
    [Serializable]
    public class FriendsPlatformResult
    {
        /// <summary>
        /// A list of friends' platform information, each represented by their PlayFabId and platform.
        /// </summary>
        public List<FriendPlatform> FriendsPlatform;
    }

    /// <summary>
    /// Represents a friend's level data, including their PlayFabId and level.
    /// </summary>
    [Serializable]
    public class FriendLevel
    {
        /// <summary>
        /// The PlayFabId of the friend.
        /// </summary>
        public string PlayFabId;

        /// <summary>
        /// The level of the friend.
        /// </summary>
        public string Level;
    }

    /// <summary>
    /// A list of friends' level data returned from the Cloud Script.
    /// </summary>
    [Serializable]
    public class FriendsLevelResult
    {
        /// <summary>
        /// A list of friends' level data, each represented by their PlayFabId and level.
        /// </summary>
        public List<FriendLevel> FriendsLevel;
    }

    /// <summary>
    /// Represents the generic ID information associated with a PlayFabId and ServiceName.
    /// </summary>
    [Serializable]
    public class GenericIdInfo
    {
        /// <summary>
        /// The PlayFabId of the player.
        /// </summary>
        public string PlayFabId;

        /// <summary>
        /// The generic ID associated with the player.
        /// </summary>
        public string GenericId;

        /// <summary>
        /// The service name associated with the generic ID.
        /// </summary>
        public string ServiceName;
    }

    /// <summary>
    /// Represents the result of the getGenericIds Cloud Script function.
    /// </summary>
    [Serializable]
    public class GetGenericIdsResult
    {
        /// <summary>
        /// A list of generic ID information for each player.
        /// </summary>
        public List<GenericIdInfo> GenericIds;
    }
}


