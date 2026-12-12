using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;

namespace SeekingForJade.Environment
{
    /// <summary>
    /// Proximity Dressing Mirror beside the Curiosities Stall.
    /// Renders a live 512x768 RenderTexture reflection ONLY when the local player stands within
    /// activationRadius (4.5m), incurring zero GPU render cost anywhere else in the valley.
    /// </summary>
    public class BazaarMirror : MonoBehaviour
    {
        public static BazaarMirror Instance { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [Header("Mirror References")]
        [SerializeField] private Camera mirrorCamera;
        [SerializeField] private MeshRenderer mirrorSurfaceRenderer;
        [SerializeField] private Transform mirrorPlaneAnchor;

        [Header("Proximity Settings")]
        [SerializeField] private float activationRadius = 4.5f;
        [SerializeField] private float renderIntervalSeconds = 0.033f;

        private RenderTexture mirrorRt;
        private Material runtimeMirrorMat;
        private float renderCooldown;
        private float playerLookupCooldown;
        private PlayerMovement cachedLocalPlayer;
        private PlayerVisuals cachedLocalVisuals;
        private PlayerToysController cachedLocalToys;

        public bool IsMirrorActive { get; private set; }
        public RenderTexture MirrorTexture => mirrorRt;

        private void Awake()
        {
            Instance = this;
            if (mirrorCamera != null)
            {
                mirrorCamera.enabled = false;
            }
            EnsureRenderTextureAndMaterial();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (mirrorCamera != null) mirrorCamera.targetTexture = null;
            if (mirrorRt != null)
            {
                mirrorRt.Release();
                Destroy(mirrorRt);
                mirrorRt = null;
            }
            if (runtimeMirrorMat != null)
            {
                Destroy(runtimeMirrorMat);
                runtimeMirrorMat = null;
            }
        }

        private void EnsureRenderTextureAndMaterial()
        {
            if (mirrorRt == null)
            {
                mirrorRt = new RenderTexture(512, 768, 24, RenderTextureFormat.ARGB32);
                mirrorRt.name = "BazaarMirror_RT";
                mirrorRt.antiAliasing = 2;
                mirrorRt.Create();
            }

            if (mirrorCamera != null)
            {
                mirrorCamera.enabled = false;
                mirrorCamera.targetTexture = mirrorRt;
            }

            if (mirrorSurfaceRenderer != null)
            {
                if (runtimeMirrorMat == null)
                {
                    Shader unlit = SeekingForJade.Core.RuntimeAssetRegistry.GetShader("Universal Render Pipeline/Unlit")
                        ?? Shader.Find("Unlit/Texture");
                    runtimeMirrorMat = new Material(unlit);
                    runtimeMirrorMat.name = "RuntimeMirrorSurface";
                }
                runtimeMirrorMat.SetTexture("_BaseMap", mirrorRt);
                runtimeMirrorMat.SetTexture("_MainTex", mirrorRt);
                // Flip U axis in URP Unlit (_BaseMap) and legacy shader properties for natural mirror reflection
                runtimeMirrorMat.SetTextureScale("_BaseMap", new Vector2(-1f, 1f));
                runtimeMirrorMat.SetTextureOffset("_BaseMap", new Vector2(1f, 0f));
                runtimeMirrorMat.mainTextureScale = new Vector2(-1f, 1f);
                runtimeMirrorMat.mainTextureOffset = new Vector2(1f, 0f);
                runtimeMirrorMat.SetColor("_BaseColor", Color.white);
                mirrorSurfaceRenderer.sharedMaterial = runtimeMirrorMat;
            }
        }

        private void LateUpdate()
        {
            if (mirrorCamera == null || mirrorSurfaceRenderer == null)
            {
                IsMirrorActive = false;
                return;
            }

            if (cachedLocalPlayer == null)
            {
                playerLookupCooldown -= Time.unscaledDeltaTime;
                if (playerLookupCooldown <= 0f)
                {
                    playerLookupCooldown = 0.5f;
                    ResolveLocalPlayer();
                }
            }

            if (cachedLocalPlayer == null || GameMenuController.IsGameplayBlocked || ShopCameraController.IsInShopFocus)
            {
                IsMirrorActive = false;
                return;
            }

            Transform anchor = mirrorPlaneAnchor != null ? mirrorPlaneAnchor : transform;
            Vector3 playerPos = cachedLocalPlayer.transform.position;
            float sqrDist = Vector3.SqrMagnitude(playerPos - anchor.position);
            if (sqrDist > activationRadius * activationRadius)
            {
                IsMirrorActive = false;
                return;
            }

            IsMirrorActive = true;
            renderCooldown -= Time.unscaledDeltaTime;
            if (renderCooldown > 0f) return;
            renderCooldown = renderIntervalSeconds;

            EnsureRenderTextureAndMaterial();

            float playerScale = cachedLocalToys != null ? cachedLocalToys.CurrentScale : 1f;
            float camHeight = Mathf.Clamp(1.18f * playerScale, 0.72f, 1.48f);
            float targetHeight = 1.02f * playerScale;
            Vector3 lookTarget = playerPos + Vector3.up * targetHeight;

            // Place mirrorCamera cleanly IN FRONT of MirrorSurfaceQuad (+anchor.forward) so MirrorBacking never blocks it
            Vector3 camOrigin = anchor.position + Vector3.up * camHeight + anchor.forward * 0.08f;
            mirrorCamera.transform.position = camOrigin;
            mirrorCamera.transform.LookAt(lookTarget, Vector3.up);
            mirrorCamera.clearFlags = CameraClearFlags.Skybox;
            mirrorCamera.nearClipPlane = 0.05f;
            mirrorCamera.farClipPlane = 45f;
            mirrorCamera.fieldOfView = Mathf.Clamp(48f / Mathf.Max(0.75f, playerScale * 0.9f), 34f, 56f);

            bool prevHands = false;
            bool prevMirrorSurface = mirrorSurfaceRenderer.enabled;
            mirrorSurfaceRenderer.enabled = false;
            if (cachedLocalVisuals != null)
            {
                cachedLocalVisuals.BeginMirrorCapture(out prevHands);
            }

            try
            {
                mirrorCamera.Render();
            }
            finally
            {
                mirrorSurfaceRenderer.enabled = prevMirrorSurface;
                if (cachedLocalVisuals != null)
                {
                    cachedLocalVisuals.EndMirrorCapture(prevHands);
                }
            }
        }

        private void ResolveLocalPlayer()
        {
            PlayerMovement[] players = FindObjectsByType<PlayerMovement>();
            for (int i = 0; i < players.Length; i++)
            {
                PlayerMovement pm = players[i];
                if (pm == null) continue;
                bool isLocal = NetworkManager.Singleton == null || !NetworkManager.Singleton.IsListening || pm.IsOwner;
                if (!isLocal) continue;

                cachedLocalPlayer = pm;
                pm.TryGetComponent(out cachedLocalVisuals);
                pm.TryGetComponent(out cachedLocalToys);
                break;
            }
        }
    }
}
