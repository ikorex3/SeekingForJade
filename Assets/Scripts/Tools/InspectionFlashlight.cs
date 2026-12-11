using SeekingForJade.Economy;
using SeekingForJade.Jade;
using SeekingForJade.Player;
using SeekingForJade.UI;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SeekingForJade.Tools
{
    public class InspectionFlashlight : MonoBehaviour
    {
        [Header("Light Components")]
        [SerializeField] private Light spotLight;
        [SerializeField] private Texture2D beamCookie;
        [SerializeField] private float maxInspectionDistance = 3.0f;

        [Header("Calibrated URP Intensities")]
        [SerializeField] private float warmBaseIntensity = 7.5f;
        [SerializeField] private float coolWhiteBaseIntensity = 8.5f;
        [SerializeField] private float uvBaseIntensity = 9.0f;
        [SerializeField] private float lightRange = 4.8f;

        [Header("Modes")]
        [SerializeField] private Color warmYellowLight = new Color(1.0f, 0.87f, 0.58f);
        [SerializeField] private Color coolWhiteLight = new Color(0.86f, 0.94f, 1.0f);
        [SerializeField] private Color uvPurpleLight = new Color(0.62f, 0.28f, 1.0f);
        [SerializeField] private int currentMode = 0; // 0 = warm, 1 = white, 2 = uv

        [Header("Audio")]
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip clickSound;

        // Cached references & active inspection state
        private NetworkObject ownerNetworkObject;
        private PlayerVisuals ownerVisuals;
        private ProceduralRock inspectedRock;
        private bool isInspectingTapeRock = false;
        private float activeBaseIntensity = 7.5f;
        private float activeBaseInnerAngle = 14f;

        public bool IsOn => spotLight != null && spotLight.enabled;
        public int CurrentMode => currentMode;
        public bool IsInspectingTapeRock => isInspectingTapeRock;

        private bool IsLocalPlayer => ownerNetworkObject == null || !ownerNetworkObject.IsSpawned || ownerNetworkObject.IsOwner;

        private void Awake()
        {
            ownerNetworkObject = GetComponentInParent<NetworkObject>();
            ownerVisuals = GetComponentInParent<PlayerVisuals>();
            if (spotLight == null)
            {
                spotLight = GetComponentInChildren<Light>();
            }
            if (spotLight != null)
            {
                spotLight.type = LightType.Spot;
                spotLight.range = lightRange;
                if (beamCookie != null)
                {
                    spotLight.cookie = beamCookie;
                }
            }
            ApplyLightMode();
        }

        private void Start()
        {
            if (IsLocalPlayer)
            {
                ownerVisuals?.SetTorchStateLocal(IsOn, currentMode);
            }
        }

        private void Update()
        {
            if (!IsLocalPlayer) return;
            if (GameMenuController.IsGameplayBlocked) return;

            var keyboard = Keyboard.current;
            if (keyboard == null) return;

            // Toggle flashlight On/Off with 'F'
            if (keyboard.fKey.wasPressedThisFrame)
            {
                TogglePower();
            }

            // Cycle modes with 'T' (Warm Yellow -> Cool White -> UV)
            if (keyboard.tKey.wasPressedThisFrame && spotLight != null && spotLight.enabled)
            {
                CycleMode();
            }

            // Raycast ahead (or illuminate Shop Focus rock directly) & compensate URP inverse-square falloff
            if (spotLight != null && spotLight.enabled)
            {
                if (ShopCameraController.IsInShopFocus && ShopCameraController.LocalInstance.FocusedRock != null)
                {
                    InspectFocusedRockDirect(ShopCameraController.LocalInstance.FocusedRock);
                }
                else
                {
                    InspectRaycast();
                }
            }
            else
            {
                if (inspectedRock != null)
                {
                    inspectedRock = null;
                    isInspectingTapeRock = false;
                    GameHUD.Instance?.SetTorchInspection(null, currentMode, false);
                }
            }
        }

        public void TogglePower()
        {
            if (spotLight != null)
            {
                spotLight.enabled = !spotLight.enabled;
                if (!spotLight.enabled)
                {
                    inspectedRock = null;
                    isInspectingTapeRock = false;
                    GameHUD.Instance?.SetTorchInspection(null, currentMode, false);
                }
                ownerVisuals?.SetTorchStateLocal(spotLight.enabled, currentMode);
                SeekingForJade.Core.TutorialManager.Instance?.NotifyFlashlightToggled(spotLight.enabled);
                if (audioSource != null && clickSound != null)
                {
                    audioSource.PlayOneShot(clickSound);
                }
            }
        }

        public void CycleMode()
        {
            currentMode = (currentMode + 1) % 3;
            ApplyLightMode();
            ownerVisuals?.SetTorchStateLocal(IsOn, currentMode);
            SeekingForJade.Core.TutorialManager.Instance?.NotifyFlashlightSpectrumCycled();
            if (audioSource != null && clickSound != null)
            {
                audioSource.PlayOneShot(clickSound);
            }
        }

        private void ApplyLightMode()
        {
            if (spotLight == null) return;

            spotLight.range = lightRange;
            if (beamCookie != null && spotLight.cookie == null)
            {
                spotLight.cookie = beamCookie;
            }

            switch (currentMode)
            {
                case 0:
                    spotLight.color = warmYellowLight;
                    spotLight.spotAngle = 28f;
                    activeBaseInnerAngle = 14f;
                    activeBaseIntensity = warmBaseIntensity;
                    break;
                case 1:
                    spotLight.color = coolWhiteLight;
                    spotLight.spotAngle = 34f;
                    activeBaseInnerAngle = 18f;
                    activeBaseIntensity = coolWhiteBaseIntensity;
                    break;
                case 2:
                    spotLight.color = uvPurpleLight;
                    spotLight.spotAngle = 30f;
                    activeBaseInnerAngle = 15f;
                    activeBaseIntensity = uvBaseIntensity;
                    break;
            }

            spotLight.innerSpotAngle = activeBaseInnerAngle;
            spotLight.intensity = activeBaseIntensity;
        }

        private void InspectRaycast()
        {
            inspectedRock = null;
            isInspectingTapeRock = false;

            bool hasUvUpgrade = WorkshopUpgradeStation.HasUvTorchUpgrade;
            float effectiveRange = hasUvUpgrade ? 4.5f : maxInspectionDistance;
            float targetLightRange = hasUvUpgrade ? lightRange * 1.35f : lightRange;
            if (!Mathf.Approximately(spotLight.range, targetLightRange))
            {
                spotLight.range = targetLightRange;
            }

            Ray ray = new Ray(transform.position, transform.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, effectiveRange))
            {
                // Smoothly attenuate spotlight intensity up close to prevent URP 1/d^2 blowout
                float closeT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1.85f, hit.distance));
                spotLight.intensity = Mathf.Lerp(activeBaseIntensity * 0.28f, activeBaseIntensity, closeT);

                ProceduralRock rock = hit.collider.GetComponentInParent<ProceduralRock>();
                if (rock != null)
                {
                    inspectedRock = rock;
                    if (rock.IsTapeWrapped)
                    {
                        isInspectingTapeRock = true;
                        spotLight.innerSpotAngle = hasUvUpgrade && currentMode == 2 ? 12f : 8f;
                        if (hasUvUpgrade && currentMode == 2)
                        {
                            rock.InspectWithLight(hit.point, hit.normal, spotLight.color, spotLight.intensity, currentMode, true);
                        }
                        GameHUD.EnsureExists().SetTorchInspection(rock, currentMode, true, hasUvUpgrade);
                        return;
                    }

                    // Contact proximity & alignment
                    float proximity = 1.0f - Mathf.Clamp01(hit.distance / effectiveRange);
                    float alignment = Mathf.Clamp01(Vector3.Dot(-hit.normal, transform.forward));

                    // Trigger calibrated subsurface optical halo without overexposing crust
                    rock.InspectWithLight(hit.point, hit.normal, spotLight.color, spotLight.intensity, currentMode, hasUvUpgrade);

                    spotLight.innerSpotAngle = Mathf.Lerp(activeBaseInnerAngle, spotLight.spotAngle * 0.78f, proximity * alignment);
                    GameHUD.EnsureExists().SetTorchInspection(rock, currentMode, false, hasUvUpgrade);
                    return;
                }
            }
            else
            {
                spotLight.intensity = activeBaseIntensity;
                spotLight.innerSpotAngle = activeBaseInnerAngle;
            }

            GameHUD.Instance?.SetTorchInspection(null, currentMode, false);
        }

        private void InspectFocusedRockDirect(ProceduralRock rock)
        {
            if (rock == null) return;

            inspectedRock = rock;
            bool hasUvUpgrade = WorkshopUpgradeStation.HasUvTorchUpgrade;
            Vector3 toRock = rock.transform.position - transform.position;
            float dist = Mathf.Max(0.35f, toRock.magnitude);
            Vector3 hitNormal = toRock.sqrMagnitude > 0.001f ? -toRock.normalized : -transform.forward;
            Vector3 hitPoint = rock.transform.position + hitNormal * 0.18f;

            float closeT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 1.85f, dist));
            spotLight.intensity = Mathf.Lerp(activeBaseIntensity * 0.30f, activeBaseIntensity, closeT);

            if (rock.IsTapeWrapped)
            {
                isInspectingTapeRock = true;
                spotLight.innerSpotAngle = hasUvUpgrade && currentMode == 2 ? 12f : 8f;
                if (hasUvUpgrade && currentMode == 2)
                {
                    rock.InspectWithLight(hitPoint, hitNormal, spotLight.color, spotLight.intensity, currentMode, true);
                }
                GameHUD.EnsureExists().SetTorchInspection(rock, currentMode, true, hasUvUpgrade);
                return;
            }

            isInspectingTapeRock = false;
            rock.InspectWithLight(hitPoint, hitNormal, spotLight.color, spotLight.intensity, currentMode, hasUvUpgrade);
            spotLight.innerSpotAngle = Mathf.Lerp(activeBaseInnerAngle, spotLight.spotAngle * 0.78f, 0.7f);
            GameHUD.EnsureExists().SetTorchInspection(rock, currentMode, false, hasUvUpgrade);
        }
    }
}
