using PlayFab.ClientModels;
using AEB.PlayFab.Friend;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AEB.Integration.Friend
{
    /// <summary>
    /// A service class for managing and retrieving Steam friends through PlayFab.
    /// </summary>
    public class SteamFriendService : PlatformFriendService
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="SteamFriendService"/> class.
        /// </summary>
        /// <param name="ownerPlayfabId">The PlayFab ID of the owner whose Steam friends are being managed.</param>
        public SteamFriendService(string ownerPlayfabId) : base(ownerPlayfabId) { }

        /// <summary>
        /// Retrieves the friends list from Steam, overriding the external source parameter
        /// to ensure the list is specific to Steam friends.
        /// </summary>
        /// <param name="externalSource">
        /// This parameter is overridden and set to <see cref="ExternalFriendSources.Steam"/>.
        /// </param>
        /// <param name="onComplete">
        /// An optional callback to invoke when the friends list is retrieved.
        /// The callback receives a list of <see cref="FriendInfo"/> objects representing the friends.
        /// </param>
        public override void GetFriends(ExternalFriendSources? externalSource = ExternalFriendSources.None, Action<List<FriendInfo>> onComplete = null)
        {
            _ = Friends.GetFriendsList(
                externalPlatformFriends: ExternalFriendSources.Steam,
                onComplete: (list) => onComplete?.Invoke(list)
            );
        }
    }
}
