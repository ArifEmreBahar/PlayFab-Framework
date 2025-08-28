using AEB.PlayFab.Authorization;
using AEB.PlayFab.Base;
using UnityEngine;

namespace AEB.UI
{
    public class ConnectUI : MonoBehaviour
    {
        [SerializeField] Transform _connecionPanel;

        void OnEnable()
        {
            AccountManager.Events.Credential.OnSignInSuccess += HandleSignInSuccess;
        }

        void OnDisable()
        {
            AccountManager.Events.Credential.OnSignInSuccess -= HandleSignInSuccess;
        }

        void HandleSignInSuccess(Account credential)
        {
            _connecionPanel.gameObject.SetActive(false);
        }
    }
}
