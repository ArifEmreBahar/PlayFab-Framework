using System;

namespace AEB.PlayFab.Base
{
    /// <summary>
    /// Represents the result of generating or retrieving a Photon room name for a player.
    /// </summary>
    [Serializable]
    public class RoomNameResult
    {
        /// <summary>
        /// The name of the Photon room assigned to the player.
        /// </summary>
        public string RoomName;
    }

    /// <summary>
    /// Represents the result of setting or retrieving a player's avatar URL.
    /// </summary>
    [Serializable]
    public class SetAvatarUrlResult
    {
        /// <summary>
        /// The URL of the player's avatar image.
        /// </summary>
        public string AvatarUrl;
    }
}
