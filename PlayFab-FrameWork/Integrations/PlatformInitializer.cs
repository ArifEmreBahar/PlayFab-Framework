using UnityEngine;
using UnityEngine.Events;

namespace AEB.Integration
{
    /// <summary>
    /// Abstract base class for platform initializers.
    /// Defines the common interface and events for all platform initializers.
    /// </summary>
    public abstract class PlatformInitializer : MonoBehaviour
    {
        #region Fields

        [Tooltip("Configuration data required for platform initialization.")]
        [SerializeField]
        protected string platformAppId = "YOUR_PLATFORM_APP_ID"; // Replace with actual App ID

        #endregion

        #region Events

        /// <summary>
        /// Invoked when the platform SDK is successfully initialized.
        /// </summary>
        public UnityEvent OnInitialized;

        /// <summary>
        /// Invoked when the platform SDK initialization fails.
        /// Provides an error message describing the failure.
        /// </summary>
        public UnityEvent<string> OnInitializationFailed;

        #endregion

        #region Unity

        protected virtual void Start()
        {
            InitializePlatform();
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes the platform SDK.
        /// Must be implemented by derived classes.
        /// </summary>
        protected abstract void InitializePlatform();

        /// <summary>
        /// Invokes the OnInitialized event.
        /// </summary>
        protected void InvokeOnInitialized()
        {
            OnInitialized?.Invoke();
        }

        /// <summary>
        /// Invokes the OnInitializationFailed event with an error message.
        /// </summary>
        /// <param name="errorMessage">Error message describing the failure.</param>
        protected void InvokeOnInitializationFailed(string errorMessage)
        {
            OnInitializationFailed?.Invoke(errorMessage);
        }

        #endregion
    }
}
