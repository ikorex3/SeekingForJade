using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Fallback camera & AudioListener active only while no local NGO PlayerObject is spawned
    /// (pre-Host lobby and after Disconnect), preventing "No cameras rendering" or missing AudioListener warnings.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public class LobbyCameraController : MonoBehaviour
    {
        private Camera lobbyCamera;
        private AudioListener lobbyListener;

        private void Awake()
        {
            lobbyCamera = GetComponent<Camera>();
            lobbyListener = GetComponent<AudioListener>();
        }

        private void LateUpdate()
        {
            bool hasLocalPlayer =
                NetworkManager.Singleton != null &&
                NetworkManager.Singleton.IsListening &&
                NetworkManager.Singleton.LocalClient != null &&
                NetworkManager.Singleton.LocalClient.PlayerObject != null;

            bool shouldEnable = !hasLocalPlayer;

            if (lobbyCamera != null && lobbyCamera.enabled != shouldEnable)
            {
                lobbyCamera.enabled = shouldEnable;
            }

            if (lobbyListener != null && lobbyListener.enabled != shouldEnable)
            {
                lobbyListener.enabled = shouldEnable;
            }
        }
    }
}
