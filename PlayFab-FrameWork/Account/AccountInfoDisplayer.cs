using AEB.PlayFab.Base;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace AEB.PlayFab.Authorization
{
    /// <summary>
    /// Displays account information in the UI.
    /// </summary>
    public class AccountInfoDisplayer : MonoBehaviour
    {
        #region Fields

        [SerializeField] protected Image profilePicture;
        [SerializeField] protected TMP_Text username;
        [SerializeField] protected TMP_Text level;
        [SerializeField] protected TMP_Text identifierDigits;

        #endregion

        #region Unity

        void OnEnable()
        {
            AccountManager.Events.Profile.OnProfileInitialized += OnProfileInitialized;
            AccountManager.Events.Profile.OnAlreadyProfileInitialized += OnProfileInitialized;
        }

        void OnDisable()
        {
            AccountManager.Events.Profile.OnProfileInitialized -= OnProfileInitialized;
            AccountManager.Events.Profile.OnAlreadyProfileInitialized -= OnProfileInitialized;
        }

        #endregion

        #region Private

        void OnProfileInitialized(Account account)
        {
            if (account == null) { Debug.LogWarning("Profile is null. Skipping profile initialization."); return; }

            profilePicture.sprite = account.Profile.Avatar.Sprite ?? profilePicture.sprite;
            username.text = !string.IsNullOrEmpty(account.Profile.UserName) ? account.Profile.UserName : "Unknown User";
            level.text = !string.IsNullOrEmpty(account.Profile.Level) ? account.Profile.Level : "0";
            identifierDigits.text = !string.IsNullOrEmpty(account.Credential.GenericID) ? $"#{account.Credential.GenericID.TrimStart('0')}" : "#?????????";
        }

        #endregion
    }
}
