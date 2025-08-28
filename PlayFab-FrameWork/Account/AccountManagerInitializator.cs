using UnityEngine;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Initializes the <see cref="AccountManager"/> with the appropriate authentication provider upon starting the game.
    /// Attach this script to a persistent GameObject in your initial scene to ensure that authentication is set up correctly.
    /// </summary>
    public class AccountManagerInitializator : MonoBehaviour
    {
        #region Fields

        /// <summary>
        /// Determines whether the <see cref="AccountManager"/> should be initialized automatically when the game starts.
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
        /// Initializes the <see cref="AccountManager"/> with the appropriate authentication provider.
        /// This method ensures that initialization occurs only once and prevents redundant sign-in attempts.
        /// </summary>
        public void Initialize()
        {
            if (!AccountManager.Initialized) 
                AccountManager.Initialize();

            AccountManager.SignIn();
        }

        #endregion
    }
}
