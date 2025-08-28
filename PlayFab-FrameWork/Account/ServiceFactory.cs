using System;
using UnityEngine;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Factory class responsible for creating instances of services based on the current platform.
    /// </summary>
    public class ServiceFactory
    {
        #region Fields

        private const string OculusAuthenticationServiceTypeName = "AEB.PlayFab.Authorization.OculusAuthenticationService";
        private const string SteamAuthenticationServiceTypeName = "AEB.PlayFab.Authorization.SteamAuthenticationService";
        private const string OculusAccountInfoServiceTypeName = "AEB.PlayFab.Authorization.OculusAccountInfoService";
        private const string SteamAccountInfoServiceTypeName = "AEB.PlayFab.Authorization.SteamAccountInfoService";

        #endregion

        #region Public

        /// <summary>
        /// Creates an appropriate authentication provider instance based on the effective platform.
        /// </summary>
        /// <returns>An implementation of <see cref="IAuthenticationService"/> suitable for the effective platform.</returns>
        /// <exception cref="NotSupportedException">Thrown when no authentication provider is defined for this platform.</exception>
        public IAuthenticationService CreateAuthenticationService()
        {
            IAuthenticationService service = new DefaultAuthenticationService();

//#if         UNITY_EDITOR
//            //service = CreateServiceViaReflection<IAuthenticationService>(nameof(DefaultAuthenticationService));
//#elif       UNITY_STANDALONE_WIN
//            service = CreateServiceViaReflection<IAuthenticationService>(SteamAuthenticationServiceTypeName);
//#elif       UNITY_ANDROID
//            //service = CreateServiceViaReflection<IAuthenticationService>(OculusAuthenticationServiceTypeName);
//#else
//            Debug.LogWarning("No account authentication service defined for this platform. Using default service.");
//#endif
            return service ?? new DefaultAuthenticationService();
        }

        /// <summary>
        /// Creates an appropriate account info provider instance based on the effective platform.
        /// </summary>
        public IAccountInfoService CreateAccountInfoService()
        {
            IAccountInfoService service = new DefaultAccountInfoService();

//#if         UNITY_EDITOR
//            //service = CreateServiceViaReflection<IAccountInfoService>(nameof(DefaultAccountInfoService));
//#elif       UNITY_STANDALONE_WIN
//            service = CreateServiceViaReflection<IAccountInfoService>(SteamAccountInfoServiceTypeName);
//#elif       UNITY_ANDROID
//            //service = CreateServiceViaReflection<IAccountInfoService>(OculusAccountInfoServiceTypeName);
//#else
//            Debug.LogWarning("No account info service defined for this platform. Using default service.");
//#endif
            return service ?? new DefaultAccountInfoService();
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
