using System;
using UnityEngine;

namespace AEB.PlayFab.Friend
{
    /// <summary>
    /// Factory class responsible for creating instances of services based on the current platform.
    /// </summary>
    public class ServiceFactory
    {
        #region Fields

        const string OculusFriendServiceTypeName = "AEB.PlayFab.Friend.OculusFriendService";
        const string SteamFriendServiceTypeName = "AEB.PlayFab.Friend.SteamFriendService";

        #endregion

        #region Public

        /// <summary>
        /// Creates an appropriate service provider instance based on the effective platform.
        /// </summary>
        /// <returns>An implementation of <see cref="PlatformFriendService"/> suitable for the effective platform.</returns>
        /// <exception cref="NotSupportedException">Thrown when no authentication provider is defined for this platform.</exception>
        public PlatformFriendService CreateAuthenticationService(string ownerPlayfabId)
        {
            PlatformFriendService service = null;

#if         UNITY_EDITOR
            service = new PlatformFriendService(ownerPlayfabId);
#elif       UNITY_STANDALONE_WIN
            service = CreateServiceViaReflection<IAuthenticationService>(SteamFriendServiceTypeName);
#elif       UNITY_ANDROID
            service = new PlatformFriendService(ownerPlayfabId);
#else
            Debug.LogWarning("No account authentication service defined for this platform. Using default service.");
#endif
            return service ?? new PlatformFriendService(ownerPlayfabId);
        }

        #endregion

        #region Private

        /// <summary>
        /// Generic method to create a service via reflection.
        /// </summary>
        static T CreateServiceViaReflection<T>(string typeName) where T : class
        {
            Type serviceType = Type.GetType(typeName);

            if (serviceType != null)
            {
                try
                {
                    object instance = Activator.CreateInstance(serviceType);
                    if (instance is T serviceInstance)
                    {
                        Debug.Log($"Successfully created instance of type: {typeName}");
                        return serviceInstance;
                    }
                    else
                    {
                        Debug.LogError($"Type {typeName} does not implement {typeof(T)}.");
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogError($"Error creating instance of type {typeName}: {ex.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"Type {typeName} not found.");
            }

            return null;
        }

        #endregion
    }
}
