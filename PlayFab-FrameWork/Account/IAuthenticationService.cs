using PlayFab;
using PlayFab.ClientModels;
using PlayFab.SharedModels;
using System;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Defines the contract for authentication providers handling user sign-in and sign-out operations.
    /// </summary>
    public interface IAuthenticationService
    {
        /// <summary>
        /// Occurs when the sign-in process completes successfully.
        /// Provides the result of the sign-in operation.
        /// </summary>
        event Action<LoginResult> OnSignInSuccess;

        /// <summary>
        /// Occurs when the sign-in process fails.
        /// Provides details about the sign-in failure.
        /// </summary>
        event Action<PlayFabError> OnSignInFailed;

        /// <summary>
        /// Occurs when the user signs out.
        /// </summary>
        event Action OnSignOut;

        /// <summary>
        /// Occurs when linking any account succeeds.
        /// Provides the result of the link operation.
        /// </summary>
        event Action<PlayFabResultCommon> OnLinkSuccess;

        /// <summary>
        /// Occurs when linking any account fails.
        /// Provides details about the link failure.
        /// </summary>
        event Action<PlayFabError> OnLinkFailed;

        /// <summary>
        /// Occurs when all steps of autantication finishes.
        /// </summary>
        event Action OnFinalized;

        /// <summary>
        /// Initiates the user sign-in process.
        /// </summary>
        void SignIn();

        /// <summary>
        /// Initiates the user sign-out process.
        /// </summary>
        void SignOut();
    }
}
