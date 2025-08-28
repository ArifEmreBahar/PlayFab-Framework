using AEB.PlayFab.Base;

namespace AEB.PlayFab.Base
{
    /// <summary>
    /// Represents a PlayFab user account with properties like PlayFab ID, session ticket, and entity ID.
    /// Manages account-related events for sign-in success and failure.
    /// </summary>
    public class Credential
    {
        /// <summary>
        /// Constructor to initialization.
        /// </summary>
        public Credential() { }

        /// <summary>
        /// Constructor to initialization.
        /// </summary>
        public Credential(string playfabId, string generidId, string sessionTicket, string entityId, Platform? platform)
        {
            PlayfabID = playfabId;
            GenericID = generidId;
            SessionTicket = sessionTicket;
            EntityId = entityId;
            Platform = platform;
        }

        /// <summary>
        /// Gets the PlayFab ID of the signed-in user.
        /// </summary>
        public string PlayfabID { get; set; }

        /// <summary>
        /// Gets the Generic ID of the signed-in user.
        /// </summary>
        public string GenericID {  get; set; }

        /// <summary>
        /// Gets the session ticket of the signed-in user.
        /// </summary>
        public string SessionTicket { get; set; }

        /// <summary>
        /// Gets the entity ID of the signed-in user.
        /// </summary>
        public string EntityId { get; set; }

        /// <summary>
        /// Gets the Platform of the signed-in user.
        /// </summary>
        public Platform? Platform { get; set; }
    }
}