using SeekingForJade.Core;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Fallback camera & AudioListener active only while no local NGO PlayerObject is spawned
    /// (pre-Host lobby and after Disconnect), preventing "No cameras rendering" or missing AudioListener warnings.
    /// Applies a subtle bazaar sway while active on the main menu.
    /// </summary>
    [RequireComponent(typeof(Camera), typeof(AudioListener))]
    public class LobbyCameraController : MonoBehaviour
    {
        private static LobbyCameraController instance;
        private static bool localPlayerPresent;

        private Camera lobbyCamera;
        private AudioListener lobbyListener;
        private Vector3 basePosition;
        private Quaternion baseRotation;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            instance = null;
            localPlayerPresent = false;
        }

        public static void SetLocalPlayerPresent(bool present)
        {
            localPlayerPresent = present;
            RefreshActiveState();
        }

        private void Awake()
        {
            instance = this;
            lobbyCamera = GetComponent<Camera>();
            lobbyListener = GetComponent<AudioListener>();
            basePosition = transform.position;
            baseRotation = transform.rotation;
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

            if (lobbyCamera != null && lobbyCamera.enabled)
            {
                GameSettingsManager.EnsureLoaded();
                lobbyCamera.fieldOfView = GameSettingsManager.FieldOfView;

                float phase = Time.unscaledTime * 0.18f;
                float yawOffset = Mathf.Sin(phase) * 2.2f;
                float lateralOffset = Mathf.Cos(phase * 0.8f) * 0.12f;
                transform.position = basePosition + (baseRotation * Vector3.right) * lateralOffset;
                transform.rotation = baseRotation * Quaternion.Euler(0f, yawOffset, 0f);
            }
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
                localPlayerPresent ||
                (NetworkManager.Singleton != null &&
                 NetworkManager.Singleton.IsListening &&
                 NetworkManager.Singleton.LocalClient != null &&
                 NetworkManager.Singleton.LocalClient.PlayerObject != null);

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
