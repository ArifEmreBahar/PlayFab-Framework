using AEB.Utilities;
using UnityEngine;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Handles account sign-out when the application is about to quit.
    /// </summary>
    public class AccountManagerTerminator : Singleton<AccountManagerTerminator>
    {
        #region Unity

        /// <summary>
        /// Subscribes to the Application.wantsToQuit event on start.
        /// </summary>
        void Start()
        {
            Application.wantsToQuit += TerminateAccount;
        }

        #endregion

        #region Public

        /// <summary>
        /// Signs out the account if AccountManager is initialized and unsubscribes from the quit event.
        /// </summary>
        /// <returns>Returns true to allow the application to quit.</returns>
        public bool TerminateAccount()
        {
            if (AccountManager.Initialized)
                AccountManager.SignOut();

            Application.wantsToQuit -= TerminateAccount;
            return true;
        }

        #endregion
    }
}
