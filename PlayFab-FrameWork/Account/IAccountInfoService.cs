using PlayFab.ClientModels;
using AEB.PlayFab.Base;
using System;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Interface for account information providers.
    /// </summary>
    public interface IAccountInfoService
    {
        /// <summary>
        /// Initializes and fetches account information.
        /// </summary>
        /// <param name="onComplete">Callback invoked with the fetched AccountInfo.</param>
        void InitializeAccountInfo(LoginResult result, Action<Account> onComplete);
    }
}
