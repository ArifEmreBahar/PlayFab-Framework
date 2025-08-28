using AEB.PlayFab.Authorization;
using System.Collections;
using System.Linq;
using UnityEngine;

namespace AEB.PlayFab.Friend
{
    /// <summary>
    /// Initializes the <see cref="FriendServiceManager"/> to manage the friend list upon starting the game.
    /// Attach this script to a persistent GameObject in your initial scene to ensure that the friend service is set up correctly.
    /// </summary>
    public class FriendManagerInitializator : MonoBehaviour
    {
        #region Fields

        /// <summary>
        /// Determines whether the <see cref="FriendServiceManager"/> should be initialized automatically when the game starts.
        /// Set to <c>true</c> by default to enable automatic initialization.
        /// </summary>
        public bool InitializeOnStart = true;

        #endregion

        #region Unity

        /// <summary>
        /// Unity's Start method called on the frame when a script is enabled just before any of the Update methods are called the first time.
        /// Initiates the initialization process based on the <see cref="InitializeOnStart"/> flag.
        /// </summary>
        public void Start()
        {
            if (!InitializeOnStart) return;

            Initialize();
        }

        #endregion

        #region Public

        /// <summary>
        /// Initializes the <see cref="FriendServiceManager"/>. This method ensures that initialization occurs
        /// only once and prevents redundant attempts to initialize the friend service.
        /// </summary>
        public void Initialize()
        {
            if (!FriendManager.Initialized)
                FriendManager.Initialize();


            StartCoroutine(GetFriends());
           
        }

        IEnumerator GetFriends()
        {
            while (!FriendManager.Initialized)
                yield return null;

            //FriendManager.GetFriends((list) => {

            //    var friendPlayFabIds = list.Select(friendInfo => friendInfo.FriendPlayFabId).ToList();

            //    FriendManager.GetOnlineStates(friendPlayFabIds, (dic) =>
            //    {
            //        foreach (var friendInfo in dic)
            //        {
            //            Debug.Log("Online Stat : " + friendInfo.Key + "  |  " + friendInfo.Value);
            //        }
            //    });

            //    FriendManager.GetFriendsLastLoginTime(friendPlayFabIds, (dic) =>
            //    {

            //        foreach (var friendInfo in dic)
            //        {
            //            Debug.Log("FriendLastLoginTime : " + friendInfo.Key + "  |  " + friendInfo.Value);
            //        }
            //    });

            //    FriendManager.GetFriendsPlatfrom(friendPlayFabIds, (dic) =>
            //    {

            //        foreach (var friendInfo in dic)
            //        {
            //            Debug.Log("FriendsPlatfrom : " + friendInfo.Key + "  |  " + friendInfo.Value);
            //        }
            //    });


            //    foreach (var friendInfo in friendPlayFabIds)
            //    {
            //        Debug.Log("AddFriendRequest : " + friendInfo);
            //        FriendManager.AddFriendRequest(friendInfo);
            //    }

            //    foreach (var friendInfo in friendPlayFabIds)
            //    {
            //        Debug.Log("GetFriendRequests : " + friendInfo);
            //        FriendManager.GetFriendRequests(AccountManager.Account.Credential.PlayfabID,
            //            (requets) =>
            //            {
            //                foreach (var requet in requets)
            //                {
            //                    //Debug.Log("REquest Friend : " + requet);
            //                }

            //            }

            //            ); ;
            //    }

            //});
        }

        #endregion
    }
}
