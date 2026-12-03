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
        private static LobbyCameraController instance;

        private Camera lobbyCamera;
        private AudioListener lobbyListener;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
        }

        private void Awake()
        {
            instance = this;
            lobbyCamera = GetComponent<Camera>();
            lobbyListener = GetComponent<AudioListener>();
            ApplyCameraState();
        }

        private void OnEnable()
        {
            instance = this;
            ApplyCameraState();
        }

        private void OnDestroy()
        {
            if (instance == this)
            {
                instance = null;
            }
        }

        private void Update()
        {
            ApplyCameraState();
        }

        private void LateUpdate()
        {
            ApplyCameraState();
        }

        public static void RefreshActiveState()
        {
            if (instance != null)
            {
                instance.ApplyCameraState();
            }
        }

        public void ApplyCameraState()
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
