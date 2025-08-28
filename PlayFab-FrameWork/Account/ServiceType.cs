using System;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Enum representing the different service types that can be linked to a PlayFab account.
    /// </summary>
    public enum ServiceType
    {
        /// <summary>
        /// Custom AEB service type.
        /// </summary>
        AEB,

        /// <summary>
        /// Oculus service type.
        /// </summary>
        Oculus,

        /// <summary>
        /// Steam service type.
        /// </summary>
        Steam,

        // Add more service types as needed...
    }

    /// <summary>
    /// Utility class for handling service types and converting them to PlayFab-compatible strings.
    /// </summary>
    public static class ServiceTypeUtility
    {
        /// <summary>
        /// Converts a <see cref="ServiceType"/> to its corresponding PlayFab-compatible service name.
        /// </summary>
        /// <param name="serviceType">The service type to convert.</param>
        /// <returns>The service name string corresponding to the <paramref name="serviceType"/>.</returns>
        /// <exception cref="ArgumentException">Thrown if the service type is not supported.</exception>
        public static string GetServiceName(ServiceType serviceType)
        {
            return serviceType switch
            {
                ServiceType.AEB => "AEBService",
                ServiceType.Oculus => "OculusService",
                ServiceType.Steam => "SteamService",
                _ => throw new ArgumentException($"Unsupported service type: {serviceType}")
            };
        }
    }
}
